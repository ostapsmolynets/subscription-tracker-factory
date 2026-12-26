using System.Globalization;
using System.Text.Json;

return Cli.Run(args);

internal sealed record Sub(string Name, decimal Price, bool Monthly, DateOnly Start);

internal static class Cli
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static int Run(string[] args)
    {
        try
        {
            if (args.Length < 1 || args[0] != "upcoming")
            {
                throw new FormatException("usage: subs upcoming --file <path.json> --today <yyyy-MM-dd>");
            }

            string? file = null;
            string? todayText = null;
            for (int i = 1; i < args.Length; i++)
            {
                if (args[i] == "--file" && i + 1 < args.Length) { file = args[++i]; }
                else if (args[i] == "--today" && i + 1 < args.Length) { todayText = args[++i]; }
                else { throw new FormatException("bad arguments"); }
            }
            if (file is null || todayText is null)
            {
                throw new FormatException("--file and --today are required");
            }

            DateOnly today = ParseDate(todayText);
            DateOnly end = today.AddDays(30);
            List<Sub> subs = Load(file);

            var rows = new List<(DateOnly Date, string Name, decimal Price)>();
            foreach (Sub s in subs)
            {
                foreach (DateOnly d in Renewals(s, today, end))
                {
                    rows.Add((d, s.Name, s.Price));
                }
            }

            rows.Sort((a, b) =>
            {
                int c = a.Date.CompareTo(b.Date);
                return c != 0 ? c : string.CompareOrdinal(a.Name, b.Name);
            });

            var sb = new System.Text.StringBuilder();
            decimal total = 0m;
            foreach (var r in rows)
            {
                sb.Append(r.Date.ToString("yyyy-MM-dd", Inv)).Append(" | ").Append(r.Name)
                  .Append(" | ").Append(r.Price.ToString("F2", Inv)).Append('\n');
                total += r.Price;
            }
            sb.Append("Total: ").Append(total.ToString("F2", Inv)).Append('\n');
            Console.Out.Write(sb.ToString());
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("error: " + ex.Message);
            return 2;
        }
    }

    private static DateOnly ParseDate(string text)
    {
        if (!DateOnly.TryParseExact(text, "yyyy-MM-dd", Inv, DateTimeStyles.None, out DateOnly d))
        {
            throw new FormatException("invalid date: " + text);
        }
        return d;
    }

    private static List<Sub> Load(string path)
    {
        string json = File.ReadAllText(path);
        using JsonDocument doc = JsonDocument.Parse(json);
        if (doc.RootElement.ValueKind != JsonValueKind.Array)
        {
            throw new FormatException("root must be an array");
        }
        var list = new List<Sub>();
        foreach (JsonElement e in doc.RootElement.EnumerateArray())
        {
            if (e.ValueKind != JsonValueKind.Object) { throw new FormatException("item must be an object"); }

            if (!e.TryGetProperty("name", out JsonElement n) || n.ValueKind != JsonValueKind.String)
            { throw new FormatException("invalid name"); }
            string name = n.GetString() ?? "";
            if (string.IsNullOrWhiteSpace(name)) { throw new FormatException("empty name"); }

            if (!e.TryGetProperty("price", out JsonElement p) || p.ValueKind != JsonValueKind.Number
                || !p.TryGetDecimal(out decimal price))
            { throw new FormatException("invalid price"); }
            if (price < 0m) { throw new FormatException("negative price"); }
            if (decimal.Round(price, 2) != price) { throw new FormatException("too many decimals"); }

            if (!e.TryGetProperty("period", out JsonElement pe) || pe.ValueKind != JsonValueKind.String)
            { throw new FormatException("invalid period"); }
            string period = pe.GetString() ?? "";
            bool monthly;
            if (period == "monthly") { monthly = true; }
            else if (period == "yearly") { monthly = false; }
            else { throw new FormatException("unknown period"); }

            if (!e.TryGetProperty("start", out JsonElement st) || st.ValueKind != JsonValueKind.String)
            { throw new FormatException("invalid start"); }
            DateOnly start = ParseDate(st.GetString() ?? "");

            list.Add(new Sub(name, price, monthly, start));
        }
        return list;
    }

    private static IEnumerable<DateOnly> Renewals(Sub s, DateOnly from, DateOnly to)
    {
        if (s.Monthly)
        {
            int startIdx = s.Start.Year * 12 + (s.Start.Month - 1);
            int fromIdx = from.Year * 12 + (from.Month - 1);
            int toIdx = to.Year * 12 + (to.Month - 1);
            for (int idx = Math.Max(startIdx, fromIdx - 1); idx <= toIdx; idx++)
            {
                int y = idx / 12, m = idx % 12 + 1;
                var d = new DateOnly(y, m, Math.Min(s.Start.Day, DateTime.DaysInMonth(y, m)));
                if (d >= s.Start && d >= from && d <= to) { yield return d; }
            }
        }
        else
        {
            for (int y = Math.Max(s.Start.Year, from.Year - 1); y <= to.Year; y++)
            {
                var d = new DateOnly(y, s.Start.Month, Math.Min(s.Start.Day, DateTime.DaysInMonth(y, s.Start.Month)));
                if (d >= s.Start && d >= from && d <= to) { yield return d; }
            }
        }
    }
}
