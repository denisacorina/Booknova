using System.Text.Json;
using System.Text.RegularExpressions;

namespace Booknova.Application.Import;

public static class ImportFileParser
{
    private static readonly string[] ExpectedHeaders =
        ["clientname", "email", "phone", "servicename", "date", "notes"];

    public static IList<ParsedImportRow> Parse(string fileName, string content)
    {
        var trimmed = content.TrimStart();
        return trimmed.StartsWith('[') || trimmed.StartsWith('{')
            ? ParseJson(content)
            : ParseCsv(content);
    }

    private static IList<ParsedImportRow> ParseCsv(string content)
    {
        var lines = content.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        if (lines.Length == 0) return [];

        // Skip header line
        var dataLines = lines[0].Split(',').Select(h => h.Trim().ToLowerInvariant()).SequenceEqual(ExpectedHeaders)
            ? lines.Skip(1).ToArray()
            : lines;

        var rows = new List<ParsedImportRow>();
        for (var i = 0; i < dataLines.Length; i++)
        {
            var parts = SplitCsvLine(dataLines[i]);
            var row = BuildRow(i + 1, parts);
            rows.Add(row);
        }
        return rows;
    }

    private static IList<ParsedImportRow> ParseJson(string content)
    {
        try
        {
            var items = JsonSerializer.Deserialize<List<JsonElement>>(content,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            if (items is null) return [];

            var rows = new List<ParsedImportRow>();
            for (var i = 0; i < items.Count; i++)
            {
                var el = items[i];
                string? Get(string key) =>
                    el.TryGetProperty(key, out var v) ? v.GetString() : null;

                var parts = new[]
                {
                    Get("clientName") ?? Get("ClientName") ?? string.Empty,
                    Get("email") ?? Get("Email") ?? string.Empty,
                    Get("phone") ?? Get("Phone") ?? string.Empty,
                    Get("serviceName") ?? Get("ServiceName") ?? string.Empty,
                    Get("date") ?? Get("Date") ?? string.Empty,
                    Get("notes") ?? Get("Notes") ?? string.Empty,
                };
                rows.Add(BuildRow(i + 1, parts));
            }
            return rows;
        }
        catch
        {
            return [new ParsedImportRow(1, string.Empty, null, null, null, null, null, false, "Invalid JSON format")];
        }
    }

    private static ParsedImportRow BuildRow(int rowNumber, string[] parts)
    {
        var clientName = parts.Length > 0 ? parts[0].Trim() : string.Empty;
        var email      = parts.Length > 1 ? parts[1].Trim() : string.Empty;
        var phone      = parts.Length > 2 ? parts[2].Trim() : string.Empty;
        var service    = parts.Length > 3 ? parts[3].Trim() : string.Empty;
        var date       = parts.Length > 4 ? parts[4].Trim() : string.Empty;
        var notes      = parts.Length > 5 ? parts[5].Trim() : string.Empty;

        if (string.IsNullOrWhiteSpace(clientName))
            return new ParsedImportRow(rowNumber, clientName, email, phone, service, date, notes,
                false, "ClientName is required");

        if (!string.IsNullOrWhiteSpace(email) && !IsValidEmail(email))
            return new ParsedImportRow(rowNumber, clientName, email, phone, service, date, notes,
                false, $"Invalid email format: {email}");

        if (!string.IsNullOrWhiteSpace(date) && !DateOnly.TryParse(date, out _))
            return new ParsedImportRow(rowNumber, clientName, email, phone, service, date, notes,
                false, $"Invalid date format: {date} (expected yyyy-MM-dd)");

        return new ParsedImportRow(rowNumber, clientName,
            string.IsNullOrWhiteSpace(email)   ? null : email,
            string.IsNullOrWhiteSpace(phone)   ? null : phone,
            string.IsNullOrWhiteSpace(service) ? null : service,
            string.IsNullOrWhiteSpace(date)    ? null : date,
            string.IsNullOrWhiteSpace(notes)   ? null : notes,
            true, null);
    }

    private static string[] SplitCsvLine(string line)
    {
        // Handle quoted fields
        var result = new List<string>();
        var inQuotes = false;
        var current = new System.Text.StringBuilder();

        foreach (var ch in line.TrimEnd('\r'))
        {
            if (ch == '"') { inQuotes = !inQuotes; }
            else if (ch == ',' && !inQuotes) { result.Add(current.ToString()); current.Clear(); }
            else { current.Append(ch); }
        }
        result.Add(current.ToString());
        return [.. result];
    }

    private static bool IsValidEmail(string email) =>
        Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.IgnoreCase);
}
