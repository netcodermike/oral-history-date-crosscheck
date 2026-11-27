using System.Text.Json;

try
{
    if (args.Length != 1) throw new ArgumentException("Pass one JSON input file");
    using var data = JsonDocument.Parse(File.ReadAllText(args[0]));
    Console.WriteLine(JsonSerializer.Serialize(Analyze(data.RootElement)));
    return 0;
}
catch (Exception error) when (error is IOException or JsonException or FormatException
                               or ArgumentException or InvalidOperationException
                               or KeyNotFoundException or ArithmeticException or IndexOutOfRangeException)
{
    Console.Error.WriteLine(error.Message);
    return 2;
}

static object Analyze(JsonElement input)
{
    var keys = new HashSet<(string Event, string Source)>();
    var claims = new List<(string Event, string Source, DateOnly Earliest, DateOnly Latest)>();
    foreach (var row in input.GetProperty("claims").EnumerateArray())
    {
        string eventId = RequiredText(row, "event");
        string source = RequiredText(row, "source");
        if (!keys.Add((eventId, source))) throw new ArgumentException("Repeat a source only for a different event.");
        string[] pieces = RequiredText(row, "date").Split("..", StringSplitOptions.TrimEntries);
        if (pieces.Length > 2) throw new ArgumentException("A date range needs two endpoints.");
        var left = Period(pieces[0]);
        var right = pieces.Length == 1 ? left : Period(pieces[1]);
        if (left.First > right.Last) throw new ArgumentException("The date range ends before it begins.");
        claims.Add((eventId, source, left.First, right.Last));
    }
    if (claims.Count is < 1 or > 1024) throw new ArgumentException("Supply 1 to 1,024 claims.");

    var events = new List<object>();
    int conflictCount = 0;
    foreach (var group in claims.GroupBy(item => item.Event, StringComparer.Ordinal)
        .OrderBy(group => group.Key, StringComparer.Ordinal))
    {
        var entries = group.OrderBy(item => item.Earliest).ThenBy(item => item.Source, StringComparer.Ordinal).ToArray();
        var conflicts = new List<object>();
        for (int i = 0; i < entries.Length; i++)
        {
            for (int j = i + 1; j < entries.Length; j++)
            {
                if (entries[i].Latest >= entries[j].Earliest) continue;
                conflicts.Add(new { earlier_source = entries[i].Source, later_source = entries[j].Source });
            }
        }
        DateOnly earliest = entries.Max(item => item.Earliest);
        DateOnly latest = entries.Min(item => item.Latest);
        if (conflicts.Count > 0) conflictCount++;
        events.Add(new
        {
            event_id = group.Key, claim_count = entries.Length,
            shared_window = earliest <= latest ? new { earliest, latest } : null,
            dates = entries.Select(item => new { source = item.Source, earliest = item.Earliest, latest = item.Latest }).ToArray(),
            conflicts,
        });
    }
    return new { event_count = events.Count, events_with_conflicts = conflictCount, events };
}

static (DateOnly First, DateOnly Last) Period(string date)
{
    var fullDate = date.Length switch { 4 => date + "-01-01", 7 => date + "-01", 10 => date, _ => "" };
    if (!DateOnly.TryParseExact(fullDate, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, out DateOnly first))
        throw new ArgumentException($"Invalid date '{date}'. Use YYYY, YYYY-MM, or YYYY-MM-DD.");
    DateOnly last = date.Length switch
    {
        4 => new DateOnly(first.Year, 12, 31),
        7 => new DateOnly(first.Year, first.Month, DateTime.DaysInMonth(first.Year, first.Month)),
        _ => first,
    };
    return (first, last);
}

static string RequiredText(JsonElement row, string key)
{
    var text = row.GetProperty(key).GetString()?.Trim();
    return string.IsNullOrEmpty(text) ? throw new ArgumentException($"Supply {key}.") : text;
}
