using System.Globalization;
using System.Text;
using System.Text.Json;

return Subs.Cli.Run(args);

namespace Subs
{
    internal sealed class InputException : Exception
    {
        public InputException(string message) : base(message) { }
    }

    internal sealed record Sub(string Name, decimal Price, bool Monthly, DateOnly Start);

    internal static class Cli
    {
        public static int Run(string[] args)
        {
            try
            {
                string output = Execute(args);
                var stdout = Console.OpenStandardOutput();
                var bytes = new UTF8Encoding(false).GetBytes(output);
                stdout.Write(bytes, 0, bytes.Length);
                stdout.Flush();
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("error: " + ex.Message);
                return 2;
            }
        }

        private static string Execute(string[] args)
        {
            if (args.Length < 1 || args[0] != "upcoming")
                throw new InputException("usage: subs upcoming --file <path.json> --today <yyyy-MM-dd>");

            string? file = null;
            string? todayText = null;
            for (int i = 1; i < args.Length; i++)
            {
                if (args[i] == "--file" && i + 1 < args.Length) file = args[++i];
                else if (args[i] == "--today" && i + 1 < args.Length) todayText = args[++i];
                else throw new InputException("unknown or incomplete argument: " + args[i]);
            }
            if (file == null || todayText == null)
                throw new InputException("--file and --today are required");

            DateOnly today = ParseDate(todayText);
            if (!File.Exists(file)) throw new InputException("file not found: " + file);
            string json = File.ReadAllText(file);
            var subs = Parse(json);

            DateOnly end = today.AddDays(30);
            var items = new List<(DateOnly Date, string Name, decimal Price)>();
            foreach (var s in subs)
            {
                foreach (var d in Renewals(s, end))
                {
                    if (d >= today && d <= end) items.Add((d, s.Name, s.Price));
                }
            }
            items.Sort((a, b) =>
            {
                int c = a.Date.CompareTo(b.Date);
                return c != 0 ? c : string.CompareOrdinal(a.Name, b.Name);
            });

            var sb = new StringBuilder();
            decimal total = 0m;
            foreach (var it in items)
            {
                sb.Append(it.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))
                  .Append(" | ").Append(it.Name).Append(" | ")
                  .Append(it.Price.ToString("F2", CultureInfo.InvariantCulture)).Append('\n');
                total += it.Price;
            }
            sb.Append("Total: ").Append(total.ToString("F2", CultureInfo.InvariantCulture)).Append('\n');
            return sb.ToString();
        }

        private static IEnumerable<DateOnly> Renewals(Sub s, DateOnly end)
        {
            int day = s.Start.Day;
            if (s.Monthly)
            {
                int y = s.Start.Year, m = s.Start.Month;
                while (true)
                {
                    var d = new DateOnly(y, m, Math.Min(day, DateTime.DaysInMonth(y, m)));
                    if (d > end) yield break;
                    yield return d;
                    m++;
                    if (m > 12) { m = 1; y++; }
                    if (y > 9999) yield break;
                }
            }
            else
            {
                for (int y = s.Start.Year; y <= 9999; y++)
                {
                    int m = s.Start.Month;
                    var d = new DateOnly(y, m, Math.Min(day, DateTime.DaysInMonth(y, m)));
                    if (d > end) yield break;
                    yield return d;
                }
            }
        }

        private static DateOnly ParseDate(string text)
        {
            if (!DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var d))
                throw new InputException("invalid date: " + text);
            return d;
        }

        private static List<Sub> Parse(string json)
        {
            JsonDocument doc;
            try { doc = JsonDocument.Parse(json); }
            catch (JsonException ex) { throw new InputException("invalid JSON: " + ex.Message); }

            using (doc)
            {
                if (doc.RootElement.ValueKind != JsonValueKind.Array)
                    throw new InputException("root must be an array");
                var list = new List<Sub>();
                foreach (var e in doc.RootElement.EnumerateArray())
                {
                    if (e.ValueKind != JsonValueKind.Object)
                        throw new InputException("subscription must be an object");

                    if (!e.TryGetProperty("name", out var nameEl) || nameEl.ValueKind != JsonValueKind.String)
                        throw new InputException("invalid name");
                    string name = nameEl.GetString() ?? "";
                    if (string.IsNullOrWhiteSpace(name)) throw new InputException("empty name");

                    if (!e.TryGetProperty("price", out var priceEl) || priceEl.ValueKind != JsonValueKind.Number)
                        throw new InputException("invalid price");
                    if (!decimal.TryParse(priceEl.GetRawText(), NumberStyles.Float,
                            CultureInfo.InvariantCulture, out var price))
                        throw new InputException("invalid price");
                    if (price < 0m) throw new InputException("negative price");
                    if (price != Math.Round(price, 2)) throw new InputException("price has more than two decimals");

                    if (!e.TryGetProperty("period", out var perEl) || perEl.ValueKind != JsonValueKind.String)
                        throw new InputException("invalid period");
                    string period = perEl.GetString() ?? "";
                    bool monthly;
                    if (period == "monthly") monthly = true;
                    else if (period == "yearly") monthly = false;
                    else throw new InputException("unknown period: " + period);

                    if (!e.TryGetProperty("start", out var startEl) || startEl.ValueKind != JsonValueKind.String)
                        throw new InputException("invalid start date");
                    var start = ParseDate(startEl.GetString() ?? "");

                    list.Add(new Sub(name, price, monthly, start));
                }
                return list;
            }
        }
    }
}
