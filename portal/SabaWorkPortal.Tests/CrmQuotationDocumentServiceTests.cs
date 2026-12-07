using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class CrmQuotationDocumentServiceTests
{
    [Fact]
    public void Render_ReplacesSplitTokensAndExpandsRows()
    {
        var result = CrmQuotationDocumentService.Render(CreateTemplate(),
            new Dictionary<string, string> { ["CustomerName"] = "Acme", ["GrandTotal"] = "125.00" },
            [new(1, "Cable", "C-1", "Copper cable", "10m", "Gauge: 4", "m", 2, 50, 0, 0, 0, 100),
             new(2, "Adapter", "A-1", "Connector", "", "Type: USB", "ea", 1, 25, 0, 0, 0, 25)]);

        Assert.True(CrmQuotationDocumentService.IsValidTemplate(result));
        using var stream = new MemoryStream(result);
        using var document = WordprocessingDocument.Open(stream, false);
        var body = document.MainDocumentPart!.Document.Body!;
        var text = string.Concat(body.Descendants<Text>().Select(node => node.Text));
        Assert.Contains("Acme", text);
        Assert.Contains("Copper cable", text);
        Assert.Contains("Gauge: 4", text);
        Assert.Contains("125.00", text);
        Assert.DoesNotContain("{{", text);
        Assert.Equal(3, body.Descendants<Table>().Single().Elements<TableRow>().Count());
    }

    [Fact]
    public void Render_RemovesTemplateLineWhenThereAreNoLines()
    {
        var result = CrmQuotationDocumentService.Render(CreateTemplate(),
            new Dictionary<string, string>(), []);
        using var stream = new MemoryStream(result);
        using var document = WordprocessingDocument.Open(stream, false);
        var rows = document.MainDocumentPart!.Document.Body!.Descendants<Table>().Single().Elements<TableRow>();
        Assert.Single(rows);
    }

    [Fact]
    public void CreateStarterTemplate_ContainsRtlFormalLayoutAndReplaceableEightColumnItems()
    {
        var bytes = CrmQuotationDocumentService.CreateStarterTemplate();
        Assert.True(CrmQuotationDocumentService.IsValidTemplate(bytes));

        using var stream = new MemoryStream(bytes);
        using var document = WordprocessingDocument.Open(stream, false);
        var body = document.MainDocumentPart!.Document.Body!;
        var text = string.Concat(body.Descendants<Text>().Select(node => node.Text));
        var tables = body.Elements<Table>().ToList();

        Assert.Contains("پیش‌فاکتور فروش", text);
        Assert.Contains("{{DocumentNumber}}", text);
        Assert.Contains("{{BuyerContact}}", text);
        Assert.Contains("{{#Lines}}", text);
        Assert.Contains("{{/Lines}}", text);
        Assert.Contains("{{GrandTotal}}", text);
        Assert.Equal(8, tables[1].Elements<TableRow>().Last().Elements<TableCell>().Count());
        Assert.NotEmpty(body.Descendants<BiDi>());
    }

    [Fact]
    public void IsValidTemplate_RejectsInvalidOrOversizedInput()
    {
        Assert.False(CrmQuotationDocumentService.IsValidTemplate(new byte[] { 1, 2, 3 }));
        Assert.False(CrmQuotationDocumentService.IsValidTemplate(new byte[5 * 1024 * 1024 + 1]));
        Assert.True(CrmQuotationDocumentService.IsValidTemplate(CrmQuotationDocumentService.CreateStarterTemplate()));
    }

    private static byte[] CreateTemplate()
    {
        using var stream = new MemoryStream();
        using (var document = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document, true))
        {
            var main = document.AddMainDocumentPart();
            var body = new Body(new Paragraph(new Run(new Text("{{Customer"), new Text("Name}}"))), new Paragraph(new Run(new Text("{{GrandTotal}}"))));
            var table = new Table();
            table.Append(new TableRow(new TableCell(new Paragraph(new Run(new Text("header"))))));
            table.Append(new TableRow(new TableCell(new Paragraph(new Run(new Text("{{#Lines}}{{Line.ProductName}} | {{Line.TechnicalSpecifications}}{{/Lines}}"))))));
            body.Append(table);
            main.Document = new Document(body);
            main.Document.Save();
        }
        return stream.ToArray();
    }
}