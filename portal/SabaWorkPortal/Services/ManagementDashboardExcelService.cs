using System.Globalization;
using ClosedXML.Excel;

namespace SabaWorkPortal.Services;

public sealed record ManagementDashboardMetric(string Name, decimal Value, string Unit, string Period, string? Note);

public static class ManagementDashboardExcelService
{
    private static readonly string[] Headers = ["شاخص", "مقدار", "واحد", "دوره", "توضیحات"];

    public static byte[] CreateTemplate()
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("DashboardData");
        for (var column = 0; column < Headers.Length; column++)
            sheet.Cell(1, column + 1).Value = Headers[column];
        sheet.Range(1, 1, 1, Headers.Length).Style.Font.Bold = true;
        sheet.Range(1, 1, 1, Headers.Length).Style.Fill.BackgroundColor = XLColor.FromHtml("#FFF1E6");
        sheet.SheetView.FreezeRows(1);
        sheet.Column(1).Width = 34;
        sheet.Column(2).Width = 20;
        sheet.Column(3).Width = 16;
        sheet.Column(4).Width = 18;
        sheet.Column(5).Width = 48;
        sheet.Range(2, 2, 101, 2).Style.NumberFormat.Format = "#,##0.00";

        var guide = workbook.Worksheets.Add("راهنما");
        guide.Cell(1, 1).Value = "قالب ورود شاخص‌های تکمیلی داشبورد مدیریت";
        guide.Cell(2, 1).Value = "هر ردیف یک شاخص مستقل است؛ نام شاخص، مقدار و واحد را تکمیل کنید.";
        guide.Cell(3, 1).Value = "این اطلاعات در بخش جداگانه داده‌های بارگذاری‌شده از Excel نمایش داده می‌شود.";
        guide.Cell(4, 1).Value = "اطلاعات واردشده جایگزین داده‌های زنده پایگاه داده یا ارقام حسابداری نمی‌شود.";
        guide.Cell(5, 1).Value = "از فرمول در سلول‌ها استفاده نکنید؛ مقدار عددی نهایی را وارد کنید.";
        guide.Cell(6, 1).Value = "حداکثر ۱۰۰ شاخص در هر فایل مجاز است. از فایل xlsx استفاده کنید.";
        guide.Column(1).Width = 110;
        guide.Range(1, 1, 1, 1).Style.Font.Bold = true;

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    public static IReadOnlyList<ManagementDashboardMetric> Read(Stream input)
    {
        ArgumentNullException.ThrowIfNull(input);
        using var workbook = new XLWorkbook(input);
        var sheet = workbook.Worksheets.FirstOrDefault(x =>
            string.Equals(x.Name, "DashboardData", StringComparison.OrdinalIgnoreCase));
        if (sheet is null) throw new InvalidDataException("شیت DashboardData در فایل پیدا نشد.");

        var used = sheet.RangeUsed();
        if (used is null || used.RowCount() < 2)
            throw new InvalidDataException("حداقل یک ردیف شاخص باید تکمیل شود.");
        if (used.RowCount() > 101 || used.ColumnCount() != Headers.Length)
            throw new InvalidDataException("حداکثر ۱۰۰ شاخص و دقیقاً پنج ستون مجاز است.");

        var headerMap = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var column = 1; column <= used.ColumnCount(); column++)
            headerMap[used.Cell(1, column).GetString().Trim()] = column;
        if (Headers.Any(header => !headerMap.ContainsKey(header)))
            throw new InvalidDataException("ساختار ستون‌ها تغییر کرده است؛ قالب جدید را دریافت کنید.");

        var result = new List<ManagementDashboardMetric>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var row = 2; row <= used.RowCount(); row++)
        {
            var nameCell = used.Cell(row, headerMap["شاخص"]);
            var valueCell = used.Cell(row, headerMap["مقدار"]);
            var unitCell = used.Cell(row, headerMap["واحد"]);
            var periodCell = used.Cell(row, headerMap["دوره"]);
            var noteCell = used.Cell(row, headerMap["توضیحات"]);
            var cells = new[] { nameCell, valueCell, unitCell, periodCell, noteCell };
            if (cells.All(cell => string.IsNullOrWhiteSpace(cell.GetFormattedString()))) continue;
            if (cells.Any(cell => cell.HasFormula))
                throw new InvalidDataException($"فرمول در ردیف {row} مجاز نیست.");

            var name = nameCell.GetString().Trim();
            if (string.IsNullOrWhiteSpace(name) || name.Length > 120)
                throw new InvalidDataException($"عنوان شاخص در ردیف {row} خالی یا بیش از حد طولانی است.");
            if (!seen.Add(name)) throw new InvalidDataException($"عنوان شاخص تکراری است: {name}");

            var valueText = NormalizeDigits(valueCell.GetFormattedString());
            if (!decimal.TryParse(valueText, NumberStyles.Number | NumberStyles.AllowLeadingSign,
                    CultureInfo.InvariantCulture, out var value))
                throw new InvalidDataException($"مقدار شاخص در ردیف {row} عدد معتبر نیست.");

            var unit = unitCell.GetString().Trim();
            var period = periodCell.GetString().Trim();
            var note = noteCell.GetString().Trim();
            if (unit.Length > 30 || period.Length > 40 || note.Length > 500)
                throw new InvalidDataException($"واحد، دوره یا توضیحات ردیف {row} بیش از حد مجاز است.");
            result.Add(new ManagementDashboardMetric(name, value, unit, period,
                string.IsNullOrWhiteSpace(note) ? null : note));
        }

        if (result.Count == 0) throw new InvalidDataException("هیچ شاخص تکمیل‌شده‌ای در فایل وجود ندارد.");
        return result;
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
}
