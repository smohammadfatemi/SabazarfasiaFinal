using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace SabaWorkPortal.Services;

/// <summary>
/// Defensive parser for Issabel CDR CSV exports. It never interprets phone numbers or
/// call identifiers as floating-point values and does not merge separate Asterisk CDR legs.
/// </summary>
public sealed class IssabelCdrCsvParser
{
    private static readonly string[] RequiredHeaders = ["date", "source", "destination", "status", "duration", "uniqueid"];

    public sealed record CdrRow(
        string DateRaw, string Source, string Destination, string Status,
        string DurationRaw, int? DurationSeconds, string UniqueId,
        string Recording, string CallerName, string AccountCode,
        string SourceChannel, string DestinationChannel, string RingGroup,
        string Cnum, string OutboundCnum, string Did, string Direction,
        string? Extension, string CallerNormalized, string CalledNormalized);

    public sealed record ParseResult(
        IReadOnlyList<CdrRow> Rows, IReadOnlyList<string> Warnings,
        string EncodingName, int DuplicateRows, int InvalidRows);

    public ParseResult Parse(byte[] content)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (content.Length == 0) throw new InvalidDataException("فایل CSV خالی است.");
        if (content.Length > 10 * 1024 * 1024) throw new InvalidDataException("حجم فایل از ۱۰ مگابایت بیشتر است.");

        var (csv, encodingName) = Decode(content);
        var delimiter = DetectDelimiter(csv);
        var records = ReadRecords(csv, delimiter);
        if (records.Count < 2) throw new InvalidDataException("فایل باید شامل سطر عنوان و حداقل یک ردیف تماس باشد.");

        var headers = records[0].Select(NormalizeHeader).ToArray();
        var indexes = headers.Select((name, index) => (name, index))
            .GroupBy(x => x.name, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First().index, StringComparer.OrdinalIgnoreCase);

        foreach (var required in RequiredHeaders)
            if (!indexes.ContainsKey(required))
                throw new InvalidDataException($"ستون ضروری «{required}» در فایل پیدا نشد.");

        string Get(IReadOnlyList<string> row, string name)
            => indexes.TryGetValue(name, out var index) && index < row.Count ? row[index].Trim() : "";

        var warnings = new List<string>();
        var rows = new List<CdrRow>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var duplicates = 0;
        var invalid = 0;

        foreach (var record in records.Skip(1))
        {
            if (record.All(string.IsNullOrWhiteSpace)) continue;
            var uniqueId = Get(record, "uniqueid");
            if (string.IsNullOrWhiteSpace(uniqueId) || uniqueId.Length > 128 || IsSpreadsheetNumber(uniqueId))
            {
                invalid++;
                warnings.Add("یک ردیف به‌دلیل شناسه تماس خالی یا تبدیل‌شده به قالب عدد علمی، قابل ورود نیست.");
                continue;
            }
            if (!seen.Add(uniqueId))
            {
                duplicates++;
                continue;
            }

            var source = Get(record, "source");
            var destination = Get(record, "destination");
            var sourceChannel = Get(record, "src. channel");
            var destinationChannel = Get(record, "dst. channel");
            var durationRaw = Get(record, "duration");
            var duration = ParseDuration(durationRaw);
            var (direction, extension) = InferDirection(source, destination, sourceChannel, destinationChannel);

            rows.Add(new CdrRow(
                Get(record, "date"), source, destination, Get(record, "status"),
                durationRaw, duration, uniqueId, Get(record, "recording"),
                Get(record, "cnam"), Get(record, "account code"),
                sourceChannel, destinationChannel, Get(record, "ring group"),
                Get(record, "cnum"), Get(record, "outbound cnum"), Get(record, "did"),
                direction, extension, NormalizePhone(source), NormalizePhone(destination)));
        }

        if (rows.Count == 0)
            warnings.Add("هیچ ردیف قابل پیش‌نمایشی وجود ندارد؛ فایل اصلی را از Issabel مستقیماً CSV ذخیره کنید و در Excel بازذخیره نکنید.");

        return new ParseResult(rows, warnings.Distinct().ToArray(), encodingName, duplicates, invalid);
    }

    public static string NormalizePhone(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || IsSpreadsheetNumber(value.Trim())) return "";
        var digits = new StringBuilder(value.Length);
        foreach (var c in value)
        {
            var d = c switch
            {
                >= '۰' and <= '۹' => (char)('0' + c - '۰'),
                >= '٠' and <= '٩' => (char)('0' + c - '٠'),
                _ => c
            };
            if (char.IsDigit(d)) digits.Append(d);
        }
        var result = digits.ToString();
        if (result.StartsWith("0098", StringComparison.Ordinal)) result = "0" + result[4..];
        else if (result.StartsWith("98", StringComparison.Ordinal) && result.Length >= 12) result = "0" + result[2..];
        return result;
    }

    private static (string Direction, string? Extension) InferDirection(string source, string destination, string srcChannel, string dstChannel)
    {
        static string? Ext(string channel)
        {
            var match = Regex.Match(channel ?? "", @"(?:SIP|PJSIP)/(?<ext>\d{2,6})-", RegexOptions.IgnoreCase);
            return match.Success ? match.Groups["ext"].Value : null;
        }
        var srcExt = Ext(srcChannel);
        var dstExt = Ext(dstChannel);
        if (srcExt is not null && dstExt is not null) return ("internal", srcExt);
        if (srcExt is not null) return ("outbound", srcExt);
        if (dstExt is not null) return ("inbound", dstExt);
        return ("unknown", null);
    }

    private static int? ParseDuration(string value)
    {
        var match = Regex.Match(value ?? "", @"^\s*(\d+)");
        return match.Success && int.TryParse(match.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds)
            ? seconds : null;
    }

    private static bool IsSpreadsheetNumber(string value)
        => Regex.IsMatch(value, @"^[+-]?\d+(?:\.\d+)?[eE][+-]?\d+$");

    private static string NormalizeHeader(string value)
    {
        var header = Regex.Replace((value ?? "").Trim().TrimStart('\uFEFF').ToLowerInvariant(), @"\s+", " ");
        return header switch
        {
            "unique id" => "uniqueid",
            "src channel" or "source channel" => "src. channel",
            "dst channel" or "destination channel" => "dst. channel",
            "caller name" => "cnam",
            "caller number" => "cnum",
            _ => header
        };
    }

    private static char DetectDelimiter(string text)
    {
        var firstLine = text.Split(['\r', '\n'], 2)[0];
        var counts = new[] { (Delimiter: ',', Count: firstLine.Count(c => c == ',')),
                             (Delimiter: ';', Count: firstLine.Count(c => c == ';')),
                             (Delimiter: '\t', Count: firstLine.Count(c => c == '\t')) };
        var best = counts.OrderByDescending(x => x.Count).First();
        return best.Count == 0 ? ',' : best.Delimiter;
    }

    private static (string Text, string Name) Decode(byte[] bytes)
    {
        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
            return (new UTF8Encoding(false, true).GetString(bytes, 3, bytes.Length - 3), "UTF-8 BOM");
        try { return (new UTF8Encoding(false, true).GetString(bytes), "UTF-8"); }
        catch (DecoderFallbackException)
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            return (Encoding.GetEncoding(1256).GetString(bytes), "Windows-1256");
        }
    }

    private static List<List<string>> ReadRecords(string text, char delimiter)
    {
        var records = new List<List<string>>();
        var row = new List<string>();
        var field = new StringBuilder();
        var quoted = false;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (c == '"')
            {
                if (quoted && i + 1 < text.Length && text[i + 1] == '"') { field.Append('"'); i++; }
                else quoted = !quoted;
            }
            else if (c == delimiter && !quoted) { row.Add(field.ToString()); field.Clear(); }
            else if ((c == '\r' || c == '\n') && !quoted)
            {
                if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
                row.Add(field.ToString()); field.Clear();
                records.Add(row); row = [];
            }
            else field.Append(c);
        }
        if (quoted) throw new InvalidDataException("ساختار CSV نامعتبر است: کوتیشن بسته نشده است.");
        if (field.Length > 0 || row.Count > 0) { row.Add(field.ToString()); records.Add(row); }
        return records;
    }
}
