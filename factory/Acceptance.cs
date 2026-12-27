using System.Text.Json;

namespace SoftwareFactory;

/// <summary>Records the human decision. It is valid only for one product version, backed by one report.</summary>
public sealed class Acceptance(string root)
{
    private sealed record Record(string Task, string ProductSha, string CheckerSha, string Report, string ReportSha,
        string AcceptedBy, DateTime AcceptedUtc);

    private readonly Checker _checker = new(root);
    private string RecordFile => Path.Combine(root, "acceptance.json");

    public Verdict Accept(string reportPath, string productId, string acceptedBy)
    {
        _checker.Preflight();
        var file = Path.GetFullPath(reportPath);
        var relative = Path.GetRelativePath(root, file).Replace('\\', '/');
        if (relative.StartsWith("..") || Path.IsPathRooted(relative)) throw new StopException("The report must be inside the repository.");

        var report = CheckEvidence(file, relative);
        if (productId.Length < 12 || !report.ProductSha.StartsWith(productId, StringComparison.Ordinal))
            throw new StopException($"You named product {productId}, but the report is about {report.ProductSha[..12]}.");

        File.WriteAllText(RecordFile, JsonSerializer.Serialize(new Record(report.Task, report.ProductSha,
            report.CheckerSha, relative, Files.Hash(file), acceptedBy, DateTime.UtcNow), Checker.Json) + "\n");
        Console.WriteLine($"ACCEPTED by {acceptedBy}: product {report.ProductSha[..12]}. Saved to acceptance.json.");
        return Verdict.ACCEPTED;
    }

    public Verdict Verify()
    {
        _checker.Preflight();
        if (!File.Exists(RecordFile)) throw new StopException("No human has accepted this product yet.");
        var record = JsonSerializer.Deserialize<Record>(File.ReadAllText(RecordFile), Checker.Json)!;

        var current = _checker.ProductSha();
        if (record.ProductSha != current)
            throw new StopException($"The acceptance is for product {record.ProductSha[..12]}, but the current product is {current[..12]}.");

        var file = Path.Combine(root, record.Report);
        CheckEvidence(file, record.Report);
        if (record.ReportSha != Files.Hash(file)) throw new StopException("The report changed after acceptance.");
        Console.WriteLine($"VALID: product {current[..12]} was accepted by {record.AcceptedBy} on {record.AcceptedUtc:yyyy-MM-dd}.");
        return Verdict.ACCEPTED;
    }

    // No report, no acceptance. The report must be about the current product, checker and task card.
    private Report CheckEvidence(string file, string name)
    {
        if (!File.Exists(file)) throw new StopException($"No report at {name}. Without evidence there is no acceptance.");
        var report = JsonSerializer.Deserialize<Report>(File.ReadAllText(file), Checker.Json)!;
        if (report.Verdict != Verdict.ACCEPTED) throw new StopException($"The report says {report.Verdict}, not ACCEPTED.");
        var current = _checker.ProductSha();
        if (report.ProductSha != current)
            throw new StopException($"The report is about product {report.ProductSha[..12]}, but the current product is {current[..12]}.");
        if (report.CheckerSha != _checker.CheckerSha()) throw new StopException("The report was made by another checker version. Run the check again.");
        if (report.TaskCardSha != _checker.TaskCardSha()) throw new StopException("The report is about another task card version.");
        return report;
    }
}
