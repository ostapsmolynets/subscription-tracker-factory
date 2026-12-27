using System.Text.Json;

namespace SoftwareFactory;

/// <summary>Lets the agent write the product in a separate folder. Only the checker decides the outcome.</summary>
public sealed class AgentRun(string root, string model, string? rehearsal = null, int? attemptSeconds = null)
{
    private const int MaxAttempts = 2;
    private const string BudgetUsd = "2";
    private readonly TimeSpan _attemptTimeout = attemptSeconds is { } s ? TimeSpan.FromSeconds(s) : TimeSpan.FromMinutes(10);
    private readonly string _agent = rehearsal == null ? model : $"fake agent ({rehearsal})";

    private sealed record Attempt(int Number, Verdict Verdict, string Reason, string ProductSha, double Seconds,
        decimal? CostUsd, string AgentSaid, string FeedbackGiven);

    private sealed record Summary(string Task, string Agent, Verdict Verdict, DateTime StartedUtc,
        List<Attempt> Attempts, decimal? TotalCostUsd, string Next);

    public Verdict Execute()
    {
        if (rehearsal != null && !FakeAgent.Modes.Contains(rehearsal))
            throw new StopException($"--rehearse must be one of: {string.Join(", ", FakeAgent.Modes)}.");
        var checker = new Checker(root);
        checker.Preflight();

        var started = DateTime.UtcNow;
        var runDir = Path.Combine(root, "runs", $"{started:yyyyMMdd-HHmmss}-{(rehearsal == null ? "agent" : $"rehearsal-{rehearsal}")}");
        var product = Path.Combine(root, "src", "Subs");
        var work = Files.TempDir();
        var agentSource = Path.Combine(work, "src");
        var attempts = new List<Attempt>();
        var feedback = "";

        // The agent gets the card, the public tests and the product code. Nothing else is copied.
        Files.Copy(product, agentSource);
        File.Copy(Path.Combine(root, "docs", "task-card.md"), Path.Combine(work, "task-card.md"));
        File.Copy(Path.Combine(root, "tests", "public", "cases.json"), Path.Combine(work, "public-cases.json"));

        for (var number = 1; number <= MaxAttempts; number++)
        {
            checker.StopIfRequested();
            Console.WriteLine($"Attempt {number}/{MaxAttempts}: {_agent} is working in {work}");
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var (cost, said) = AskAgent(work, feedback);
            var seconds = Math.Round(clock.Elapsed.TotalSeconds, 1);

            checker.Preflight(); // The repository itself must still be untouched.
            var attemptDir = Path.Combine(runDir, $"attempt-{number}");
            var report = checker.Evaluate(agentSource, $"agent-attempt-{number}");
            checker.Save(report, agentSource, attemptDir);
            checker.Print(report, attemptDir);
            attempts.Add(new Attempt(number, report.Verdict, report.Reason, report.ProductSha, seconds, cost, said, feedback.Trim()));

            if (report.Verdict == Verdict.ACCEPTED && rehearsal == null)
            {
                foreach (var (relative, file) in Files.List(product))
                    if (relative.EndsWith(".cs")) File.Delete(file);
                Files.Copy(agentSource, product);
                break;
            }
            feedback = Feedback(report);
        }

        var verdict = attempts[^1].Verdict;
        var next = verdict == Verdict.ACCEPTED
            ? "The code is in src/Subs, not committed. A human reviews it and decides."
            : "Attempt limit reached. A human takes over.";
        decimal? total = attempts.All(a => a.CostUsd != null) ? attempts.Sum(a => a.CostUsd) : null;
        File.WriteAllText(Path.Combine(runDir, "summary.json"), JsonSerializer.Serialize(
            new Summary("SUB-01", _agent, verdict, started, attempts, total, next), Checker.Json) + "\n");
        Console.WriteLine($"\n{verdict} after {attempts.Count} attempt(s), cost: {(total is { } t ? $"${t:0.00}" : "unknown")}. {next}");
        return verdict;
    }

    private (decimal? Cost, string Said) AskAgent(string work, string feedback)
    {
        var prompt = $"""
            Implement the task in task-card.md. Read it first, then public-cases.json.
            Change or add only C# files inside src/. Do not change Subs.csproj or any other file.
            You cannot run code here. An independent checker builds and tests your work afterwards.
            Finish with a two-sentence summary.
            {feedback}
            """;

        // No shell, no web, no MCP, no personal settings. File tools are confined to the working folder.
        string[] args =
        [
            "-p", "--restricted", "--safe-mode", "--strict-mcp-config", "--no-session-persistence",
            "--tools", "Read,Edit,Write,Glob,Grep", "--permission-mode", "acceptEdits",
            "--model", model, "--max-budget-usd", BudgetUsd, "--output-format", "json"
        ];
        var run = rehearsal == null
            ? Processes.Run("claude", args, work, _attemptTimeout, prompt)
            : Processes.Run("dotnet", [typeof(AgentRun).Assembly.Location, "fake-agent", rehearsal,
                Path.Combine(root, "controls", "drift", "Program.cs")], work, _attemptTimeout, prompt);
        if (run.TimedOut) return (null, "Stopped: the time limit was reached.");

        try
        {
            using var json = JsonDocument.Parse(run.Stdout);
            var result = json.RootElement;
            var said = result.TryGetProperty("result", out var text) ? text.GetString() ?? "" : "";
            if (run.ExitCode != 0 || result.GetProperty("is_error").GetBoolean())
                throw new StopException($"The agent did not finish: {said} {run.Stderr}");
            return (result.GetProperty("total_cost_usd").GetDecimal(), said);
        }
        catch (JsonException)
        {
            throw new StopException($"The agent gave no readable result: {run.Stdout} {run.Stderr}");
        }
    }

    // Acceptance failures are reported as a count only, so the agent never learns the hidden cases.
    private static string Feedback(Report report)
    {
        var stage = report.Stages[^1];
        var publicDetails = stage.Name == "public tests"
            ? string.Join('\n', stage.Failures!.Select(f => $"{f.Id}: expected {f.Expected}\nactual {f.Actual}"))
            : "";
        return $"Your previous attempt was rejected at stage '{stage.Name}': {stage.Detail}\n{publicDetails}";
    }
}
