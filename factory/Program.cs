using SoftwareFactory;

// Exit codes: 0 = ACCEPTED, 1 = REJECTED, 2 = NOT_EARNED (stopped, or the environment failed).
try
{
    var command = args.FirstOrDefault();
    var options = Options(args.Skip(1).ToArray());
    var root = Files.FindRoot();

    var verdict = command switch
    {
        "check" => new Checker(root).Check(
            Path.GetFullPath(options.GetValueOrDefault("source", Path.Combine(root, "src", "Subs"))),
            options.GetValueOrDefault("label", "check")),
        "run" => new AgentRun(root, options.GetValueOrDefault("model", "claude-sonnet-5-5")).Execute(),
        _ => throw new StopException("Usage: factory check [--source <dir>] [--label <text>] | factory run [--model <id>]")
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
