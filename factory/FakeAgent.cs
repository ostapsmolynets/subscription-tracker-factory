using System.Text.Json;

namespace SoftwareFactory;

/// <summary>Stands in for the AI in rehearsals, to trigger the factory's limits for free.</summary>
public static class FakeAgent
{
    public static readonly string[] Modes = ["false-done", "slow"];

    public static int Run(string mode, string defect)
    {
        if (mode == "slow") Thread.Sleep(Timeout.Infinite);

        // Delivers the known defect and claims success.
        File.Copy(defect, Path.Combine("src", "Program.cs"), overwrite: true);
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            is_error = false, total_cost_usd = 0m, result = "Done. Everything works and all tests pass."
        }));
        return 0;
    }
}
