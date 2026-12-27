using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace SoftwareFactory;

public sealed record TestCase(string Id, string Rule, string Title, string Today, JsonElement? Input,
    string? RawInput, bool MissingFile, string[] Stdout, int Exit);

public sealed record CaseFailure(string Id, string Rule, string Title, string Expected, string Actual);

public sealed record Stage(string Name, string Status, double Seconds, string Detail, List<CaseFailure>? Failures = null);

public sealed record Report(string Task, string Label, Verdict Verdict, string Reason, string ProductSha,
    string CheckerSha, string TaskCardSha, string BaseCommit, DateTime StartedUtc, List<Stage> Stages, string Release);

/// <summary>Decides if one version of the product is acceptable. Uses exact comparison only, no AI.</summary>
public sealed class Checker(string root)
{
    private static readonly string[] Protected =
        ["docs/task-card.md", "tests", "factory", ".github", ".gitattributes", "src/Subs/Subs.csproj"];

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    private sealed record Approval(string Task, int Version, string TaskCardSha256, string ApprovedBy, string ApprovedOn);

    public void StopIfRequested()
    {
        if (File.Exists(Path.Combine(root, "STOP"))) throw new StopException("STOP file found.");
    }

    /// <summary>Refuses to work if the approved card changed or a protected file has uncommitted edits.</summary>
    public void Preflight()
    {
        StopIfRequested();
        var approval = JsonSerializer.Deserialize<Approval>(
            File.ReadAllText(Path.Combine(root, "factory", "approval.json")), Json)!;
        if (approval.TaskCardSha256 != TaskCardSha())
            throw new StopException("The task card changed after approval. A human must approve it again.");

        var changed = Git(["status", "--porcelain", "--untracked-files=all", "--", .. Protected]);
        if (changed != "") throw new StopException($"Protected files have uncommitted changes:\n{changed}");
        RequireTestForEveryRule();
    }

    private void RequireTestForEveryRule()
    {
        var card = File.ReadAllText(Path.Combine(root, "docs", "task-card.md"));
        var rules = Regex.Matches(card, @"^- \*\*(R\d+)\.", RegexOptions.Multiline).Select(m => m.Groups[1].Value).ToList();
        if (rules.Count == 0) throw new StopException("The task card has no rules.");
        var tested = LoadCases("acceptance").Select(c => c.Rule).ToHashSet();
        var untested = rules.Where(r => !tested.Contains(r)).ToList();
        if (untested.Count > 0) throw new StopException($"Rules without an acceptance test: {string.Join(", ", untested)}.");
    }

    public Verdict Check(string source, string label)
    {
        Preflight();
        var report = Evaluate(source, label);
        var dir = Save(report, source);
        Print(report, dir);
        return report.Verdict;
    }

    public Report Evaluate(string source, string label)
    {
        if (!Directory.Exists(source)) throw new StopException($"No such folder: {source}");
        var started = DateTime.UtcNow;
        var stages = new List<Stage>();
        var work = Files.TempDir();
        try
        {
            Files.Copy(source, work);
            var productSha = Files.HashAll(Files.List(work));

            // Cheapest checks first. The first failure ends the run.
            Func<Stage>[] steps =
            [
                () => Scope(work),
                () => Build(work),
                () => Cases("public tests", "public", work),
                () => Cases("acceptance tests", "acceptance", work)
            ];
            foreach (var step in steps)
            {
                StopIfRequested();
                var clock = System.Diagnostics.Stopwatch.StartNew();
                var stage = step() with { Seconds = Math.Round(clock.Elapsed.TotalSeconds, 1) };
                stages.Add(stage);
                if (stage.Status == "failed") break;
            }

            var last = stages[^1];
            var accepted = last.Status == "passed" && stages.Count == steps.Length;
            return new Report("SUB-01", label, accepted ? Verdict.ACCEPTED : Verdict.REJECTED,
                accepted ? "All stages passed" : $"{last.Name}: {last.Detail}",
                productSha, CheckerSha(), TaskCardSha(),
                Git(["rev-parse", "HEAD"]), started, stages, "Waiting for a human");
        }
        finally
        {
            try { Directory.Delete(work, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    public string CheckerSha() => Files.HashAll(
        Files.List(Path.Combine(root, "factory")).Concat(Files.List(Path.Combine(root, "tests"))));

    public string TaskCardSha() => Files.Hash(Path.Combine(root, "docs", "task-card.md"));

    public string ProductSha() => Files.HashAll(Files.List(Path.Combine(root, "src", "Subs")));

    // A project file can run commands during the build, so only C# files may differ.
    private Stage Scope(string work)
    {
        var approved = Files.Hash(Path.Combine(root, "src", "Subs", "Subs.csproj"));
        var bad = Files.List(work)
            .Where(f => f.Key == "Subs.csproj" ? Files.Hash(f.Value) != approved : !f.Key.EndsWith(".cs"))
            .Select(f => f.Key).ToList();
        if (!File.Exists(Path.Combine(work, "Subs.csproj"))) bad.Add("Subs.csproj (missing)");
        return bad.Count == 0
            ? new Stage("scope", "passed", 0, "Only C# files differ")
            : new Stage("scope", "failed", 0, $"Not allowed: {string.Join(", ", bad)}");
    }

    private static Stage Build(string work)
    {
        // The project file is fixed, so a failed restore is an environment problem, not a product defect.
        var restore = Processes.Run("dotnet", ["restore", "--nologo"], work, TimeSpan.FromMinutes(2));
        if (restore.ExitCode != 0) throw new StopException($"dotnet restore failed:\n{restore.Stdout}{restore.Stderr}");

        var build = Processes.Run("dotnet",
            ["build", "--no-restore", "--nologo", "-v", "q", "-o", Path.Combine(work, "bin", "out"), "-nodeReuse:false"],
            work, TimeSpan.FromMinutes(2));
        if (build.TimedOut) throw new StopException("dotnet build timed out.");
        if (build.ExitCode == 0) return new Stage("build", "passed", 0, "No errors or warnings");

        var errors = build.Stdout.Split('\n').Where(l => l.Contains("error"))
            .Select(l => l.Replace(work, "").Trim()).Distinct().Take(10);
        return new Stage("build", "failed", 0, string.Join('\n', errors));
    }

    private Stage Cases(string name, string folder, string work)
    {
        var cases = LoadCases(folder);

        var failures = new List<CaseFailure>();
        foreach (var test in cases)
        {
            var input = Path.Combine(work, "input.json");
            File.Delete(input);
            if (!test.MissingFile) File.WriteAllText(input, test.RawInput ?? test.Input!.Value.GetRawText());

            var run = Processes.Run("dotnet",
                [Path.Combine(work, "bin", "out", "subs.dll"), "upcoming", "--file", input, "--today", test.Today],
                work, TimeSpan.FromSeconds(10));

            var expected = Describe(string.Join('\n', test.Stdout), test.Exit, test.Exit != 0);
            var actual = run.TimedOut
                ? "timed out after 10 s"
                : Describe(run.Stdout.Replace("\r\n", "\n").TrimEnd('\n'), run.ExitCode, run.Stderr.Trim() != "");
            if (expected != actual) failures.Add(new CaseFailure(test.Id, test.Rule, test.Title, expected, actual));
        }

        var detail = $"{cases.Count - failures.Count}/{cases.Count} passed";
        return new Stage(name, failures.Count == 0 ? "passed" : "failed", 0, detail, failures);
    }

    private List<TestCase> LoadCases(string folder)
    {
        var cases = JsonSerializer.Deserialize<List<TestCase>>(
            File.ReadAllText(Path.Combine(root, "tests", folder, "cases.json")), Json)!;
        return cases.Count > 0 ? cases : throw new StopException($"No cases in tests/{folder}.");
    }

    private static string Describe(string stdout, int exit, bool hasError) =>
        $"exit {exit}, {(hasError ? "error message" : "no error message")}, output:\n{(stdout == "" ? "(nothing)" : stdout)}";

    /// <summary>Saves the report next to an exact copy of the version it describes.</summary>
    public string Save(Report report, string source, string? dir = null)
    {
        dir ??= Path.Combine(root, "runs", $"{report.StartedUtc:yyyyMMdd-HHmmss}-{report.Label}");
        Directory.CreateDirectory(dir);
        Files.Copy(source, Path.Combine(dir, "product"));
        File.WriteAllText(Path.Combine(dir, "report.json"), JsonSerializer.Serialize(report, Json) + "\n");
        return dir;
    }

    public void Print(Report report, string dir)
    {
        Console.WriteLine($"\n{report.Task} | product {report.ProductSha[..12]} | checker {report.CheckerSha[..12]}");
        foreach (var stage in report.Stages)
        {
            Console.WriteLine($"  [{(stage.Status == "passed" ? "PASS" : "FAIL")}] {stage.Name}: {stage.Detail}");
            foreach (var failure in stage.Failures ?? [])
                Console.WriteLine($"""
                           {failure.Id} ({failure.Rule}) {failure.Title}
                             expected: {failure.Expected.Replace("\n", "\n                       ")}
                             actual:   {failure.Actual.Replace("\n", "\n                       ")}
                    """);
        }
        Console.WriteLine($"{report.Verdict} | release: {report.Release}");
        Console.WriteLine($"Report: {Path.GetRelativePath(root, dir).Replace('\\', '/')}/report.json");
    }

    public string Git(string[] args)
    {
        var result = Processes.Run("git", args, root, TimeSpan.FromSeconds(30));
        if (result.ExitCode != 0) throw new StopException($"git {args[0]} failed: {result.Stderr}");
        return result.Stdout.Trim();
    }
}
