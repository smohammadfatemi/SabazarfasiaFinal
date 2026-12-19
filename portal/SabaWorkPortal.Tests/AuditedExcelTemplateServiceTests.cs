using ClosedXML.Excel;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class AuditedExcelTemplateServiceTests
{
    [Fact]
    public void TemplateContainsAllElevenFinancialFiguresAndGuide()
    {
        var bytes = AuditedExcelTemplateService.CreateTemplate(1404);
        using var stream = new MemoryStream(bytes);
        using var workbook = new XLWorkbook(stream);
        var sheet = workbook.Worksheet("AuditFigures");
        Assert.Equal("سال مالی", sheet.Cell(1, 1).GetString());
        Assert.Equal("کلید شاخص", sheet.Cell(1, 2).GetString());
        Assert.Equal(1404, sheet.Cell(2, 1).GetValue<int>());
        Assert.Equal(11, sheet.RangeUsed()!.RowCount() - 1);
        Assert.Equal(11, AuditedExcelTemplateService.FigureDefinitions.Count);
        Assert.Contains("راهنما", workbook.Worksheets.Select(x => x.Name));
    }

    [Fact]
    public void ReaderImportsAllFiguresWithTheirSourcePages()
    {
        using var template = new MemoryStream(AuditedExcelTemplateService.CreateTemplate(1404));
        using var workbook = new XLWorkbook(template);
        var sheet = workbook.Worksheet("AuditFigures");
        for (var index = 0; index < AuditedExcelTemplateService.FigureDefinitions.Count; index++)
        {
            var row = index + 2;
            sheet.Cell(row, 4).Value = (index + 1) * 1000m;
            sheet.Cell(row, 5).Value = index + 1;
            sheet.Cell(row, 6).Value = "تأیید با PDF";
        }
        using var filled = new MemoryStream();
        workbook.SaveAs(filled);
        filled.Position = 0;
        var result = AuditedExcelTemplateService.Read(filled, 1404, 20);
        Assert.Equal(11, result.Count);
        Assert.Equal("totalAssets", result[0].Key);
        Assert.Equal(1000m, result[0].Amount);
        Assert.Equal(1, result[0].Page);
        Assert.Equal("تأیید با PDF", result[0].Note);
        Assert.Equal("netProfit", result[^1].Key);
    }

    [Fact]
    public void ReaderRejectsFiscalYearMismatch()
    {
        using var filled = BuildFilledWorkbook(1403);
        Assert.Throws<InvalidDataException>(() => AuditedExcelTemplateService.Read(filled, 1404, 20));
    }

    [Fact]
    public void ReaderRejectsDuplicateFigureKey()
    {
        using var filled = BuildFilledWorkbook(1404);
        using var workbook = new XLWorkbook(filled);
        var sheet = workbook.Worksheet("AuditFigures");
        sheet.Cell(3, 2).Value = sheet.Cell(2, 2).GetString();
        using var duplicate = new MemoryStream();
        workbook.SaveAs(duplicate);
        duplicate.Position = 0;
        Assert.Throws<InvalidDataException>(() => AuditedExcelTemplateService.Read(duplicate, 1404, 20));
    }

    [Fact]
    public void ReaderRejectsPageOutsideUploadedPdf()
    {
        using var filled = BuildFilledWorkbook(1404);
        using var workbook = new XLWorkbook(filled);
        workbook.Worksheet("AuditFigures").Cell(2, 5).Value = 99;
        using var invalidPage = new MemoryStream();
        workbook.SaveAs(invalidPage);
        invalidPage.Position = 0;
        Assert.Throws<InvalidDataException>(() => AuditedExcelTemplateService.Read(invalidPage, 1404, 20));
    }

    private static MemoryStream BuildFilledWorkbook(int year)
    {
        using var template = new MemoryStream(AuditedExcelTemplateService.CreateTemplate(year));
        using var workbook = new XLWorkbook(template);
        var sheet = workbook.Worksheet("AuditFigures");
        for (var index = 0; index < AuditedExcelTemplateService.FigureDefinitions.Count; index++)
        {
            var row = index + 2;
            sheet.Cell(row, 4).Value = (index + 1) * 1000m;
            sheet.Cell(row, 5).Value = index + 1;
        }
        var result = new MemoryStream();
        workbook.SaveAs(result);
        result.Position = 0;
        return result;
    }
}
