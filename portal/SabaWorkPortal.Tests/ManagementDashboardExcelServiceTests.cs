using ClosedXML.Excel;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class ManagementDashboardExcelServiceTests
{
    [Fact]
    public void Read_ParsesPersianDigitsAndKeepsSupplementalRows()
    {
        using var workbook = CreateWorkbook();
        var sheet = workbook.Worksheet("DashboardData");
        sheet.Cell(2, 1).Value = "نرخ ضایعات";
        sheet.Cell(2, 2).Value = "۱۲٫۵";
        sheet.Cell(2, 3).Value = "درصد";
        sheet.Cell(2, 4).Value = "آذر ۱۴۰۵";
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;
        var rows = ManagementDashboardExcelService.Read(stream);
        Assert.Single(rows);
        Assert.Equal("نرخ ضایعات", rows[0].Name);
        Assert.Equal(12.5m, rows[0].Value);
        Assert.Equal("درصد", rows[0].Unit);
    }

    [Fact]
    public void Read_RejectsDuplicateMetricNames()
    {
        using var workbook = CreateWorkbook();
        var sheet = workbook.Worksheet("DashboardData");
        sheet.Cell(2, 1).Value = "تولید";
        sheet.Cell(2, 2).Value = 10;
        sheet.Cell(3, 1).Value = "تولید";
        sheet.Cell(3, 2).Value = 11;
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;
        Assert.Throws<InvalidDataException>(() => ManagementDashboardExcelService.Read(stream));
    }

    [Fact]
    public void Read_RejectsFormulaCells()
    {
        using var workbook = CreateWorkbook();
        var sheet = workbook.Worksheet("DashboardData");
        sheet.Cell(2, 1).Value = "تولید";
        sheet.Cell(2, 2).FormulaA1 = "1+2";
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;
        Assert.Throws<InvalidDataException>(() => ManagementDashboardExcelService.Read(stream));
    }

    private static XLWorkbook CreateWorkbook()
    {
        var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("DashboardData");
        sheet.Cell(1, 1).Value = "شاخص";
        sheet.Cell(1, 2).Value = "مقدار";
        sheet.Cell(1, 3).Value = "واحد";
        sheet.Cell(1, 4).Value = "دوره";
        sheet.Cell(1, 5).Value = "توضیحات";
        return workbook;
    }
}
