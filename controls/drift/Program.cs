using System.Globalization;
using System.Text.Json;

// CONTROL VERSION WITH A PLANTED DEFECT. Not the product. See NextDate below.

if (args is not ["upcoming", "--file", var path, "--today", var todayText])
    return Fail("Usage: subs upcoming --file <path.json> --today <yyyy-MM-dd>");
if (!TryDate(todayText, out var today)) return Fail("Invalid --today date.");

var renewals = new List<(DateOnly Date, string Name, decimal Price)>();
try
{
    using var json = JsonDocument.Parse(File.ReadAllText(path));
    foreach (var item in json.RootElement.EnumerateArray())
    {
        var name = item.GetProperty("name").GetString();
        var price = item.GetProperty("price").GetDecimal();
        var period = item.GetProperty("period").GetString();
        if (string.IsNullOrWhiteSpace(name)) return Fail("A subscription has no name.");
        if (price < 0 || decimal.Round(price, 2) != price) return Fail($"Invalid price for {name}.");
        if (period is not ("monthly" or "yearly")) return Fail($"Unknown period for {name}.");
        if (!TryDate(item.GetProperty("start").GetString(), out var date)) return Fail($"Invalid start date for {name}.");

        for (; date <= today.AddDays(30); date = NextDate(date, period))
            if (date >= today) renewals.Add((date, name, price));
    }
}
catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException
    or InvalidOperationException or KeyNotFoundException or FormatException)
{
    return Fail($"Cannot read subscriptions: {e.Message}");
}

foreach (var r in renewals.OrderBy(r => r.Date).ThenBy(r => r.Name, StringComparer.Ordinal))
    Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{r.Date:yyyy-MM-dd} | {r.Name} | {r.Price:0.00}"));
Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"Total: {renewals.Sum(r => r.Price):0.00}"));
return 0;

// DEFECT: steps from the previous renewal, so 31 January -> 28 February -> 28 March.
static DateOnly NextDate(DateOnly previous, string period) =>
    period == "monthly" ? previous.AddMonths(1) : previous.AddYears(1);

static bool TryDate(string? text, out DateOnly date) =>
    DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

static int Fail(string message)
{
    Console.Error.WriteLine(message);
    return 2;
}
