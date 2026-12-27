using System.Globalization;
using System.Text.Json;

static int Fail(string message)
{
    Console.Error.WriteLine(message);
    return 2;
}

if (args.Length < 1 || args[0] != "upcoming")
{
    return Fail("Usage: subs upcoming --file <path.json> --today <yyyy-MM-dd>");
}

string? file = null;
string? todayText = null;
for (int i = 1; i < args.Length; i++)
{
    if (args[i] == "--file" && i + 1 < args.Length) { file = args[++i]; }
    else if (args[i] == "--today" && i + 1 < args.Length) { todayText = args[++i]; }
    else { return Fail("Unknown or incomplete argument: " + args[i]); }
}

if (file == null || todayText == null)
{
    return Fail("Both --file and --today are required.");
}

if (!DateOnly.TryParseExact(todayText, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly today))
{
    return Fail("Invalid --today date.");
}

var rows = new List<(DateOnly Date, string Name, decimal Price)>();
try
{
    if (!File.Exists(file)) { return Fail("File not found: " + file); }
    string text = File.ReadAllText(file);
    using JsonDocument doc = JsonDocument.Parse(text);
    if (doc.RootElement.ValueKind != JsonValueKind.Array) { return Fail("Input must be a JSON array."); }

    DateOnly end = today.AddDays(30);

    foreach (JsonElement item in doc.RootElement.EnumerateArray())
    {
        if (item.ValueKind != JsonValueKind.Object) { return Fail("Each subscription must be an object."); }

        if (!item.TryGetProperty("name", out JsonElement nameEl) || nameEl.ValueKind != JsonValueKind.String) { return Fail("Invalid name."); }
        string name = nameEl.GetString() ?? "";
        if (name.Trim().Length == 0) { return Fail("Empty name."); }

        if (!item.TryGetProperty("price", out JsonElement priceEl) || priceEl.ValueKind != JsonValueKind.Number) { return Fail("Invalid price."); }
        if (!decimal.TryParse(priceEl.GetRawText(), NumberStyles.Float, CultureInfo.InvariantCulture, out decimal price)) { return Fail("Invalid price."); }
        if (price < 0) { return Fail("Negative price."); }
        if (Math.Round(price, 2) != price) { return Fail("Price has more than two decimals."); }

        if (!item.TryGetProperty("period", out JsonElement periodEl) || periodEl.ValueKind != JsonValueKind.String) { return Fail("Invalid period."); }
        string period = periodEl.GetString() ?? "";
        if (period != "monthly" && period != "yearly") { return Fail("Unknown period."); }

        if (!item.TryGetProperty("start", out JsonElement startEl) || startEl.ValueKind != JsonValueKind.String) { return Fail("Invalid start."); }
        if (!DateOnly.TryParseExact(startEl.GetString(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly start)) { return Fail("Invalid start date."); }

        for (int k = 0; ; k++)
        {
            DateOnly d;
            try
            {
                d = period == "monthly" ? start.AddMonths(k) : start.AddYears(k);
            }
            catch (ArgumentOutOfRangeException)
            {
                break;
            }
            if (d > end) { break; }
            if (d >= today) { rows.Add((d, name, price)); }
        }
    }
}
catch (JsonException)
{
    return Fail("Invalid JSON.");
}
catch (Exception ex)
{
    return Fail("Error: " + ex.Message);
}

rows.Sort((a, b) =>
{
    int c = a.Date.CompareTo(b.Date);
    return c != 0 ? c : string.CompareOrdinal(a.Name, b.Name);
});

decimal total = 0m;
var output = new System.Text.StringBuilder();
foreach (var r in rows)
{
    total += r.Price;
    output.Append(r.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))
          .Append(" | ").Append(r.Name).Append(" | ")
          .Append(r.Price.ToString("F2", CultureInfo.InvariantCulture)).Append('\n');
}
output.Append("Total: ").Append(total.ToString("F2", CultureInfo.InvariantCulture)).Append('\n');
Console.Out.Write(output.ToString());
return 0;
