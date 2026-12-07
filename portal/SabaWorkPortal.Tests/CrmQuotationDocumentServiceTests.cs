using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class CrmQuotationDocumentServiceTests
{
    [Fact]
    public void Render_ReplacesHeaderFieldsAndRepeatsMarkedLineRow()
    {
        var template = CreateTemplate();
        var fields = new Dictionary<string, string>
        {
            ["DocumentNumber"] = "QT-2026-001",
            ["CustomerName"] = "Saba Zarf Asia"
        };
        var lines = new[]
        {
            new QuotationDocumentLine(1, "Cookware", "P-01", "Pan", "", "Thickness: 3 mm", "pcs", 2, 100, 0, 0, 0, 200),
            new QuotationDocumentLine(2, "Cookware", "P-02", "Pot", "", "Capacity: 5 L", "pcs", 1, 250, 0, 0, 0, 250)
        };

        var result = CrmQuotationDocumentService.Render(template, fields, lines);
        using var stream = new MemoryStream(result);
        using var document = WordprocessingDocument.Open(stream, false);
        var body = document.MainDocumentPart!.Document.Body!;
        var text = string.Concat(body.Descendants<Text>().Select(x => x.Text));

        Assert.Contains("QT-2026-001", text);
        Assert.Contains("Saba Zarf Asia", text);
        Assert.Contains("Pan", text);
        Assert.Contains("Pot", text);
        Assert.Contains("Thickness: 3 mm", text);
        Assert.DoesNotContain("{{", text);
        Assert.Equal(2, body.Descendants<Table>().Single().Elements<TableRow>().Count());
    }

    [Fact]
    public void CreateStarterTemplate_ProducesValidDocxWithRequiredPlaceholders()
    {
        var bytes = CrmQuotationDocumentService.CreateStarterTemplate();
        using var stream = new MemoryStream(bytes);
        using var document = WordprocessingDocument.Open(stream, false);
        var text = string.Concat(document.MainDocumentPart!.Document.Descendants<Text>().Select(x => x.Text));
        Assert.Contains("{{DocumentNumber}}", text);
        Assert.Contains("{{CustomerName}}", text);
        Assert.Contains("{{#Lines}}", text);
        Assert.Contains("{{GrandTotal}}", text);
    }

    [Fact]
    public void Render_ReplacesPlaceholderSplitAcrossWordRuns_AndRemovesLineMarkerWhenNoLines()
    {
        using var stream = new MemoryStream();
        using (var document = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document, true))
        {
            var main = document.AddMainDocumentPart();
            main.Document = new Document(new Body(
                new Paragraph(new Run(new Text("{{Customer")), new Run(new Text("Name}}"))),
                new Table(new TableRow(new TableCell(new Paragraph(new Run(new Text("{{#Lines}}{{Line.ProductName}}{{/Lines}}"))))))));
            main.Document.Save();
        }

        var result = CrmQuotationDocumentService.Render(stream.ToArray(),
            new Dictionary<string, string> { ["CustomerName"] = "Split Token Customer" },
            Array.Empty<QuotationDocumentLine>());
        using var output = new MemoryStream(result);
        using var rendered = WordprocessingDocument.Open(output, false);
        var body = rendered.MainDocumentPart!.Document.Body!;
        var text = string.Concat(body.Descendants<Text>().Select(x => x.Text));

        Assert.Contains("Split Token Customer", text);
        Assert.DoesNotContain("{{", text);
        Assert.Empty(body.Descendants<Table>().Single().Elements<TableRow>());
    }

    private static byte[] CreateTemplate()
    {
        using var stream = new MemoryStream();
        using (var document = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document, true))
        {
            var main = document.AddMainDocumentPart();
            main.Document = new Document(new Body(
                new Paragraph(new Run(new Text("Invoice {{DocumentNumber}} for {{CustomerName}}"))),
                new Table(new TableRow(new TableCell(new Paragraph(new Run(new Text(
                    "{{#Lines}}{{Line.Number}} - {{Line.ProductName}} : {{Line.Total}} ({{Line.TechnicalSpecifications}}){{/Lines}}"))))))
            ));
            main.Document.Save();
        }
        return stream.ToArray();
    }
}