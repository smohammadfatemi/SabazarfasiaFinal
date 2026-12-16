using System.Globalization;
using ClosedXML.Excel;

namespace SabaWorkPortal.Services;

public sealed record AuditedExcelFigure(string Key, string Label, decimal Amount, int Page, string? Note);

public static class AuditedExcelTemplateService
{
    public static IReadOnlyList<(string Key, string Label)> FigureDefinitions { get; } =
        Array.AsReadOnly(new (string Key, string Label)[]
        {
            ("totalAssets", "جمع دارایی‌ها"),
            ("nonCurrentAssets", "دارایی‌های غیرجاری"),
            ("currentAssets", "دارایی‌های جاری"),
            ("totalLiabilities", "جمع بدهی‌ها"),
            ("currentLiabilities", "بدهی‌های جاری"),
            ("totalEquity", "حقوق مالکانه"),
            ("netSales", "فروش خالص"),
            ("costOfGoodsSold", "بهای تمام‌شده کالای فروش‌رفته"),
            ("grossProfit", "سود ناخالص"),
            ("operatingProfit", "سود عملیاتی"),
            ("netProfit", "سود خالص")
        });

    private static readonly string[] Headers =
        ["سال مالی", "کلید شاخص", "عنوان شاخص", "مبلغ حسابرسی (ریال)", "شماره صفحه", "توضیحات"];

    public static byte[] CreateTemplate(int fiscalYear)
    {
        if (fiscalYear is < 1300 or > 1500)
            throw new ArgumentOutOfRangeException(nameof(fiscalYear));

        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("AuditFigures");
        for (var column = 0; column < Headers.Length; column++)
            sheet.Cell(1, column + 1).Value = Headers[column];

        for (var index = 0; index < FigureDefinitions.Count; index++)
        {
            var row = index + 2;
            var figure = FigureDefinitions[index];
            sheet.Cell(row, 1).Value = fiscalYear;
            sheet.Cell(row, 2).Value = figure.Key;
            sheet.Cell(row, 3).Value = figure.Label;
            sheet.Cell(row, 4).Value = "";
            sheet.Cell(row, 5).Value = "";
            sheet.Cell(row, 6).Value = "";
            sheet.Cell(row, 4).Style.NumberFormat.Format = "#,##0.00";
        }

        sheet.Range(1, 1, 1, Headers.Length).Style.Font.Bold = true;
        sheet.Range(1, 1, 1, Headers.Length).Style.Fill.BackgroundColor = XLColor.FromHtml("#FFF1E6");
        sheet.Columns().AdjustToContents();
        sheet.SheetView.FreezeRows(1);

        var guide = workbook.Worksheets.Add("راهنما");
        guide.Cell(1, 1).Value = "قالب ورود ارقام صورت‌های مالی حسابرسی‌شده";
        guide.Cell(2, 1).Value = "سال مالی باید با سال انتخاب‌شده در پورتال یکسان باشد.";
        guide.Cell(3, 1).Value = "کلید شاخص‌ها را تغییر ندهید؛ مبلغ‌ها را به ریال و شماره صفحه را مطابق PDF وارد کنید.";
        guide.Cell(4, 1).Value = "پس از بارگذاری، ارقام در فرم بازبینی نمایش داده می‌شوند و فقط پس از کنترل انسانی ذخیره خواهند شد.";
        guide.Column(1).Width = 110;
        guide.Range(1, 1, 1, 1).Style.Font.Bold = true;

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    public static IReadOnlyList<AuditedExcelFigure> Read(Stream input, int fiscalYear, int pageCount)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (fiscalYear is < 1300 or > 1500) throw new InvalidDataException("سال مالی معتبر نیست.");
        if (pageCount < 1) throw new InvalidDataException("تعداد صفحات PDF معتبر نیست.");

        using var workbook = new XLWorkbook(input);
        var sheet = workbook.Worksheets.FirstOrDefault(x =>
            string.Equals(x.Name, "AuditFigures", StringComparison.OrdinalIgnoreCase));
        if (sheet is null) throw new InvalidDataException("شیت AuditFigures در قالب پیدا نشد.");

        var used = sheet.RangeUsed();
        if (used is null || used.RowCount() < FigureDefinitions.Count + 1)
            throw new InvalidDataException("قالب باید شامل هر ۱۱ سرفصل مالی باشد.");

        var headers = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var column = 1; column <= used.ColumnCount(); column++)
            headers[used.Cell(1, column).GetString().Trim()] = column;
        if (Headers.Any(header => !headers.ContainsKey(header)))
            throw new InvalidDataException("ستون‌های قالب تغییر کرده‌اند؛ فایل نمونه جدید را دریافت کنید.");

        var definitions = FigureDefinitions.ToDictionary(x => x.Key, x => x.Label, StringComparer.Ordinal);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var results = new List<AuditedExcelFigure>();
        for (var row = 2; row <= used.RowCount(); row++)
        {
            var key = used.Cell(row, headers["کلید شاخص"]).GetString().Trim();
            var rowHasData = Enumerable.Range(1, Headers.Length)
                .Any(column => !string.IsNullOrWhiteSpace(used.Cell(row, column).GetFormattedString()));
            if (!rowHasData) continue;
            if (string.IsNullOrWhiteSpace(key))
                throw new InvalidDataException($"کلید شاخص در ردیف {row} خالی است.");
            if (!definitions.TryGetValue(key, out var label))
                throw new InvalidDataException($"کلید شاخص ناشناخته در ردیف {row}: {key}");
            if (!seen.Add(key))
                throw new InvalidDataException($"شاخص تکراری در قالب: {key}");

            var yearText = NormalizeDigits(used.Cell(row, headers["سال مالی"]).GetFormattedString());
            if (!int.TryParse(yearText, NumberStyles.None, CultureInfo.InvariantCulture, out var year) || year != fiscalYear)
                throw new InvalidDataException($"سال مالی ردیف {row} با سال گزارش PDF یکسان نیست.");

            var amountText = used.Cell(row, headers["مبلغ حسابرسی (ریال)"]).GetFormattedString();
            if (!TryParseAmount(amountText, out var amount))
                throw new InvalidDataException($"مبلغ حسابرسی در ردیف {row} معتبر نیست.");

            var pageText = NormalizeDigits(used.Cell(row, headers["شماره صفحه"]).GetFormattedString());
            if (!int.TryParse(pageText, NumberStyles.None, CultureInfo.InvariantCulture, out var page) ||
                page < 1 || page > pageCount)
                throw new InvalidDataException($"شماره صفحه ردیف {row} باید بین ۱ و {pageCount} باشد.");

            var note = used.Cell(row, headers["توضیحات"]).GetString().Trim();
            results.Add(new AuditedExcelFigure(key, label, amount, page,
                string.IsNullOrWhiteSpace(note) ? null : note));
        }

        if (seen.Count != FigureDefinitions.Count)
            throw new InvalidDataException("هر ۱۱ شاخص باید دقیقاً یک‌بار در قالب تکمیل شود.");
        return results.OrderBy(x => FigureDefinitions.ToList().FindIndex(d => d.Key == x.Key)).ToArray();
    }

    private static string NormalizeDigits(string value)
    {
        var chars = value.Select(character => character switch
        {
            >= '۰' and <= '۹' => (char)('0' + character - '۰'),
            >= '٠' and <= '٩' => (char)('0' + character - '٠'),
            _ => character
        }).ToArray();
        return new string(chars).Replace("٬", "").Replace(",", "").Replace("٫", ".").Trim();
    }

    private static bool TryParseAmount(string value, out decimal amount) =>
        decimal.TryParse(NormalizeDigits(value), NumberStyles.Number | NumberStyles.AllowLeadingSign,
            CultureInfo.InvariantCulture, out amount);
}
