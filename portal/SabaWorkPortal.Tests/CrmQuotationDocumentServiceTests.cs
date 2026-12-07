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
        Assert.NotNull(tables[1].Elements<TableRow>().First().GetFirstChild<TableRowProperties>()?.GetFirstChild<TableHeader>());
        Assert.NotEmpty(body.Descendants<BiDi>());
    }

    [Fact]
    public void Render_ReplacesLegacyDocPropertyFieldsAndExpandsLegacyItemRows()
    {
        using var source = new MemoryStream();
        using (var document = WordprocessingDocument.Create(source, WordprocessingDocumentType.Document, true))
        {
            var main = document.AddMainDocumentPart();
            var itemRow = new TableRow(
                new TableCell(new Paragraph(
                    new Run(new FieldChar { FieldCharType = FieldCharValues.Begin }),
                    new Run(new FieldCode(" DOCPROPERTY DisplayIndex \\* MERGEFORMAT ")),
                    new Run(new FieldChar { FieldCharType = FieldCharValues.Separate }),
                    new Run(new Text("0")),
                    new Run(new FieldChar { FieldCharType = FieldCharValues.End }))),
                new TableCell(new Paragraph(
                    new Run(new FieldChar { FieldCharType = FieldCharValues.Begin }),
                    new Run(new FieldCode(" DOCPROPERTY Name \\* MERGEFORMAT ")),
                    new Run(new FieldChar { FieldCharType = FieldCharValues.Separate }),
                    new Run(new Text("old product")),
                    new Run(new FieldChar { FieldCharType = FieldCharValues.End }))),
                new TableCell(new Paragraph(
                    new Run(new FieldChar { FieldCharType = FieldCharValues.Begin }),
                    new Run(new FieldCode(" DOCPROPERTY CrmProperty15 \\* MERGEFORMAT ")),
                    new Run(new FieldChar { FieldCharType = FieldCharValues.Separate }),
                    new Run(new Text("old spec")),
                    new Run(new FieldChar { FieldCharType = FieldCharValues.End }))));
            main.Document = new Document(new Body(new Table(
                new TableRow(new TableCell(new Paragraph(new Run(new Text("header"))))),
                itemRow)));
            main.Document.Save();
        }

        var result = CrmQuotationDocumentService.Render(source.ToArray(),
            new Dictionary<string, string>(),
            [new(1, "Group", "P-01", "محصول اول", "", "", "عدد", 2, 100, 0, 0, 0, 200, ["گرید 304"]),
             new(2, "Group", "P-02", "محصول دوم", "", "", "عدد", 3, 100, 0, 0, 0, 300, ["گرید 316"])]);

        using var output = new MemoryStream(result);
        using var rendered = WordprocessingDocument.Open(output, false);
        var body = rendered.MainDocumentPart!.Document.Body!;
        var text = string.Concat(body.Descendants<Text>().Select(node => node.Text));
        Assert.Contains("محصول اول", text);
        Assert.Contains("محصول دوم", text);
        Assert.Contains("گرید 304", text);
        Assert.Contains("گرید 316", text);
        Assert.DoesNotContain("old product", text);
        Assert.DoesNotContain("old spec", text);
        Assert.Equal(3, body.Descendants<Table>().Single().Elements<TableRow>().Count());
    }

    [Theory]
    [InlineData(0, "صفر ریال")]
    [InlineData(125, "یکصد و بیست و پنج ریال")]
    [InlineData(1250000, "یک میلیون و دویست و پنجاه هزار ریال")]
    [InlineData(42.5, "چهل و دو و پنجاه صدم ریال")]
    public void AmountInPersianWords_ConvertsWholeAndFractionalAmounts(decimal amount, string expected)
    {
        Assert.Equal(expected, CrmQuotationDocumentService.AmountInPersianWords(amount, "IRR"));
    }

    [Fact]
    public void Render_MarksExpandedLegacyRowsAsNonSplittable()
    {
        using var source = new MemoryStream();
        using (var document = WordprocessingDocument.Create(source, WordprocessingDocumentType.Document, true))
        {
            var main = document.AddMainDocumentPart();
            var row = new TableRow(
                new TableCell(new Paragraph(
                    new Run(new FieldChar { FieldCharType = FieldCharValues.Begin }),
                    new Run(new FieldCode(" DOCPROPERTY Name ")),
                    new Run(new FieldChar { FieldCharType = FieldCharValues.Separate }),
                    new Run(new Text("old")),
                    new Run(new FieldChar { FieldCharType = FieldCharValues.End }))));
            main.Document = new Document(new Body(new Table(row)));
            main.Document.Save();
        }

        var result = CrmQuotationDocumentService.Render(source.ToArray(), new Dictionary<string, string>(),
            [new(1, "", "", "کالای آزمایشی", "", "", "عدد", 1, 100, 0, 0, 0, 100)]);
        using var output = new MemoryStream(result);
        using var rendered = WordprocessingDocument.Open(output, false);
        var expanded = rendered.MainDocumentPart!.Document.Body!.Descendants<TableRow>().Single();
        Assert.NotNull(expanded.GetFirstChild<TableRowProperties>()?.GetFirstChild<CantSplit>());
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