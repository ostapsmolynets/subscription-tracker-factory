using SoftwareFactory;

// Exit codes: 0 = ACCEPTED, 1 = REJECTED, 2 = NOT_EARNED (stopped, refused, or the environment failed).
const string usage = """
    Usage:
      factory check  [--source <dir>] [--label <text>]
      factory run    [--model <id>]
      factory run    --rehearse <false-done|slow> [--attempt-seconds <n>]
      factory accept --report <report.json> --product <id> --by <name>
      factory verify
    """;

try
{
    var command = args.FirstOrDefault();
    if (command == "fake-agent") return FakeAgent.Run(args[1], args[2]);

    var options = Options(args.Skip(1).ToArray());
    var root = Files.FindRoot();

    var verdict = command switch
    {
        "check" => new Checker(root).Check(
            Path.GetFullPath(options.GetValueOrDefault("source", Path.Combine(root, "src", "Subs"))),
            options.GetValueOrDefault("label", "check")),
        "run" => new AgentRun(root, options.GetValueOrDefault("model", "claude-sonnet-5-5"),
            options.GetValueOrDefault("rehearse"), Seconds(options)).Execute(),
        "accept" => new Acceptance(root).Accept(Required(options, "report"), Required(options, "product"), Required(options, "by")),
        "verify" => new Acceptance(root).Verify(),
        _ => throw new StopException(usage)
    };
    return (int)verdict;
}
catch (StopException e)
{
    Console.Error.WriteLine($"NOT_EARNED: {e.Message}");
    return (int)Verdict.NOT_EARNED;
}

static Dictionary<string, string> Options(string[] rest)
{
    var result = new Dictionary<string, string>();
    for (var i = 0; i < rest.Length; i += 2)
    {
        if (!rest[i].StartsWith("--") || i + 1 >= rest.Length) throw new StopException($"Bad option: {rest[i]}");
        result[rest[i][2..]] = rest[i + 1];
    }
    return result;
}

static string Required(Dictionary<string, string> options, string name) =>
    options.TryGetValue(name, out var value) && value.Trim() != "" ? value : throw new StopException($"--{name} is required.\n{usage}");

static int? Seconds(Dictionary<string, string> options)
{
    if (!options.TryGetValue("attempt-seconds", out var text)) return null;
    if (!options.ContainsKey("rehearse")) throw new StopException("--attempt-seconds only works with --rehearse.");
    return int.TryParse(text, out var value) && value > 0 ? value : throw new StopException("--attempt-seconds must be a positive number.");
}
