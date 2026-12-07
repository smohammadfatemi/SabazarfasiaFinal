using System.Globalization;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace SabaWorkPortal.Services;

public sealed record QuotationDocumentLine(int Number, string ProductGroup, string ProductCode,
    string ProductName, string Description, string TechnicalSpecifications, string Unit, decimal Quantity, decimal UnitPrice,
    decimal Discount, decimal Tax, decimal Fees, decimal Total);

public static class CrmQuotationDocumentService
{
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    public static byte[] Render(byte[] template, IReadOnlyDictionary<string, string> fields,
        IReadOnlyList<QuotationDocumentLine> lines)
    {
        using var output = new MemoryStream(template.Length + 4096);
        output.Write(template);
        output.Position = 0;
        using (var document = WordprocessingDocument.Open(output, true))
        {
            var main = document.MainDocumentPart!;
            var parts = new List<OpenXmlPart> { main };
            parts.AddRange(main.HeaderParts);
            parts.AddRange(main.FooterParts);
            foreach (var part in parts)
            {
                OpenXmlElement? root = part switch
                {
                    MainDocumentPart p => p.Document,
                    HeaderPart p => p.Header,
                    FooterPart p => p.Footer,
                    _ => null
                };
                if (root is null) continue;
                foreach (var table in root.Descendants<Table>())
                {
                    foreach (var templateRow in table.Elements<TableRow>()
                                 .Where(row => ReadText(row).Contains("{{#Lines}}", StringComparison.Ordinal))
                                 .ToList())
                    {
                        foreach (var line in lines)
                        {
                            var clone = (TableRow)templateRow.CloneNode(true);
                            var replacements = new Dictionary<string, string>(fields, StringComparer.Ordinal);
                            foreach (var pair in LineFields(line)) replacements[pair.Key] = pair.Value;
                            foreach (var paragraph in clone.Descendants<Paragraph>())
                                ReplaceParagraph(paragraph, replacements);
                            table.InsertBefore(clone, templateRow);
                        }
                        templateRow.Remove();
                    }
                }
                foreach (var paragraph in root.Descendants<Paragraph>())
                    ReplaceParagraph(paragraph, fields);
            }
            main.Document.Save();
        }
        return output.ToArray();
    }

    public static byte[] CreateStarterTemplate()
    {
        using var stream = new MemoryStream();
        using (var document = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document, true))
        {
            var main = document.AddMainDocumentPart();
            var body = new Body();
            body.Append(new Paragraph(new ParagraphProperties(new Justification { Val = JustificationValues.Center }),
                new Run(new RunProperties(new Bold(), new FontSize { Val = "32" }), new Text("پیش‌فاکتور"))));
            body.Append(new Paragraph(new Run(new Text("شماره: {{DocumentNumber}}    تاریخ: {{IssueDate}}    اعتبار: {{ValidUntil}}"))));
            body.Append(new Paragraph(new Run(new Text("مشتری: {{CustomerName}}"))));
            body.Append(new Paragraph(new Run(new Text("موضوع: {{CustomerSubject}}    ارز: {{Currency}}"))));
            var table = new Table();
            table.Append(new TableProperties(new TableBorders(
                new TopBorder { Val = BorderValues.Single, Size = 6 },
                new BottomBorder { Val = BorderValues.Single, Size = 6 },
                new LeftBorder { Val = BorderValues.Single, Size = 6 },
                new RightBorder { Val = BorderValues.Single, Size = 6 },
                new InsideHorizontalBorder { Val = BorderValues.Single, Size = 4 },
                new InsideVerticalBorder { Val = BorderValues.Single, Size = 4 })));
            table.Append(new TableRow(Cell("ردیف"), Cell("کد کالا"), Cell("شرح کالا"), Cell("تعداد"), Cell("قیمت واحد"), Cell("مبلغ")));
            table.Append(new TableRow(Cell("{{#Lines}}{{Line.Number}}"), Cell("{{Line.ProductCode}}"),
                Cell("{{Line.ProductName}}"), Cell("{{Line.Quantity}}"), Cell("{{Line.UnitPrice}}"),
                Cell("{{Line.Total}}{{/Lines}}")));
            body.Append(table);
            body.Append(new Paragraph(new Run(new Text("جمع جزء: {{Subtotal}}    تخفیف: {{DiscountTotal}}"))));
            body.Append(new Paragraph(new Run(new Text("مالیات: {{TaxTotal}}    هزینه‌ها: {{FeesTotal}}"))));
            body.Append(new Paragraph(new Run(new Text("مبلغ نهایی: {{GrandTotal}} {{Currency}}"))));
            body.Append(new Paragraph(new Run(new Text("شرایط پرداخت: {{PaymentTerms}}"))));
            body.Append(new Paragraph(new Run(new Text("شرایط تحویل: {{DeliveryTerms}}"))));
            body.Append(new Paragraph(new Run(new Text("توضیحات: {{CommercialNotes}}"))));
            main.Document = new Document(body);
            main.Document.Save();
        }
        return stream.ToArray();

        static TableCell Cell(string value) => new(new TableCellProperties(new TableCellWidth
            { Type = TableWidthUnitValues.Auto }), new Paragraph(new Run(new Text(value))));
    }

    private static Dictionary<string, string> LineFields(QuotationDocumentLine line) => new(StringComparer.Ordinal)
    {
        ["Line.Number"] = line.Number.ToString(Invariant),
        ["Line.ProductGroup"] = line.ProductGroup,
        ["Line.ProductCode"] = line.ProductCode,
        ["Line.ProductName"] = line.ProductName,
        ["Line.Description"] = line.Description,
        ["Line.TechnicalSpecifications"] = line.TechnicalSpecifications,
        ["Line.Unit"] = line.Unit,
        ["Line.Quantity"] = line.Quantity.ToString("N2", Invariant),
        ["Line.UnitPrice"] = line.UnitPrice.ToString("N2", Invariant),
        ["Line.Discount"] = line.Discount.ToString("N2", Invariant),
        ["Line.Tax"] = line.Tax.ToString("N2", Invariant),
        ["Line.Fees"] = line.Fees.ToString("N2", Invariant),
        ["Line.Total"] = line.Total.ToString("N2", Invariant)
    };

    private static void ReplaceParagraph(Paragraph paragraph, IReadOnlyDictionary<string, string> fields)
    {
        var texts = paragraph.Descendants<Text>().ToList();
        if (texts.Count == 0) return;
        var combined = string.Concat(texts.Select(x => x.Text));
        if (combined.Length == 0) return;
        foreach (var pair in fields)
            combined = combined.Replace("{{" + pair.Key + "}}", pair.Value ?? "", StringComparison.Ordinal);
        combined = combined.Replace("{{#Lines}}", "", StringComparison.Ordinal)
                           .Replace("{{/Lines}}", "", StringComparison.Ordinal);
        texts[0].Text = combined;
        texts[0].Space = SpaceProcessingModeValues.Preserve;
        for (var i = 1; i < texts.Count; i++) texts[i].Text = "";
    }

    private static string ReadText(OpenXmlElement element) => string.Concat(element.Descendants<Text>().Select(x => x.Text));
}