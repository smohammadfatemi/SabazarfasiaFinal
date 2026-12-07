using System.Globalization;
using System.IO.Compression;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace SabaWorkPortal.Services;

public sealed record QuotationDocumentLine(
    int Number,
    string ProductGroup,
    string ProductCode,
    string ProductName,
    string Description,
    string TechnicalSpecifications,
    string Unit,
    decimal Quantity,
    decimal UnitPrice,
    decimal Discount,
    decimal Tax,
    decimal Fees,
    decimal Total);

public static class CrmQuotationDocumentService
{
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    public static bool IsValidTemplate(ReadOnlyMemory<byte> bytes)
    {
        if (bytes.Length is <= 0 or > 5 * 1024 * 1024)
            return false;

        try
        {
            using var input = new MemoryStream(bytes.ToArray(), writable: false);
            using (var archive = new ZipArchive(input, ZipArchiveMode.Read))
            {
                if (archive.Entries.Count > 1000 || archive.Entries.Sum(entry => entry.Length) > 25 * 1024 * 1024 ||
                    archive.GetEntry("[Content_Types].xml") is null || archive.GetEntry("word/document.xml") is null)
                    return false;
            }

            using var documentStream = new MemoryStream(bytes.ToArray(), writable: false);
            using var document = WordprocessingDocument.Open(documentStream, false);
            return document.MainDocumentPart?.Document is not null;
        }
        catch (Exception exception) when (exception is InvalidDataException or OpenXmlPackageException or System.Xml.XmlException)
        {
            return false;
        }
    }

    public static byte[] Render(byte[] template, IReadOnlyDictionary<string, string> fields,
        IReadOnlyList<QuotationDocumentLine> lines)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(fields);
        ArgumentNullException.ThrowIfNull(lines);
        if (!IsValidTemplate(template))
            throw new InvalidDataException("The quotation template is not a valid DOCX document.");

        using var output = new MemoryStream(template.Length + 4096);
        output.Write(template);
        output.Position = 0;
        using (var document = WordprocessingDocument.Open(output, true))
        {
            var main = document.MainDocumentPart ?? throw new InvalidDataException("The DOCX has no main document part.");
            var parts = new List<OpenXmlPart> { main };
            parts.AddRange(main.HeaderParts);
            parts.AddRange(main.FooterParts);
            foreach (var part in parts)
            {
                var root = part switch
                {
                    MainDocumentPart value => (OpenXmlElement?)value.Document,
                    HeaderPart value => value.Header,
                    FooterPart value => value.Footer,
                    _ => null
                };
                if (root is null)
                    continue;

                foreach (var table in root.Descendants<Table>())
                {
                    foreach (var templateRow in table.Elements<TableRow>()
                                 .Where(row => ReadText(row).Contains("{{#Lines}}", StringComparison.Ordinal))
                                 .ToList())
                    {
                        foreach (var line in lines)
                        {
                            var replacements = new Dictionary<string, string>(fields, StringComparer.Ordinal);
                            foreach (var pair in LineFields(line))
                                replacements[pair.Key] = pair.Value;
                            var row = (TableRow)templateRow.CloneNode(true);
                            foreach (var paragraph in row.Descendants<Paragraph>())
                                ReplaceParagraph(paragraph, replacements);
                            table.InsertBefore(row, templateRow);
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
            var body = new Body(
                new Paragraph(new Run(new Text("پیش‌فاکتور"))),
                new Paragraph(new Run(new Text("شماره: {{DocumentNumber}} | تاریخ: {{IssueDate}} | مشتری: {{CustomerName}}"))),
                new Paragraph(new Run(new Text("موضوع: {{CustomerSubject}} | ارز: {{Currency}}"))));
            var table = new Table();
            table.Append(new TableRow(Cell("ردیف"), Cell("شرح کالا"), Cell("تعداد"), Cell("قیمت واحد"), Cell("مبلغ")));
            table.Append(new TableRow(Cell("{{#Lines}}{{Line.Number}}"), Cell("{{Line.ProductName}}"),
                Cell("{{Line.Quantity}}"), Cell("{{Line.UnitPrice}}"), Cell("{{Line.Total}}{{/Lines}}")));
            body.Append(table);
            body.Append(new Paragraph(new Run(new Text("جمع جزء: {{Subtotal}} | تخفیف: {{DiscountTotal}} | مالیات: {{TaxTotal}}"))));
            body.Append(new Paragraph(new Run(new Text("هزینه‌ها: {{FeesTotal}} | مبلغ نهایی: {{GrandTotal}} {{Currency}}"))));
            body.Append(new Paragraph(new Run(new Text("شرایط پرداخت: {{PaymentTerms}} | شرایط تحویل: {{DeliveryTerms}}"))));
            body.Append(new Paragraph(new Run(new Text("مشخصات فنی ردیف: {{Line.TechnicalSpecifications}}"))));
            main.Document = new Document(body);
            main.Document.Save();
        }
        return stream.ToArray();

        static TableCell Cell(string value) => new(new Paragraph(new Run(new Text(value))));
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
        if (texts.Count == 0)
            return;
        var combined = string.Concat(texts.Select(text => text.Text));
        foreach (var pair in fields)
            combined = combined.Replace("{{" + pair.Key + "}}", pair.Value ?? "", StringComparison.Ordinal);
        combined = combined.Replace("{{#Lines}}", "", StringComparison.Ordinal)
            .Replace("{{/Lines}}", "", StringComparison.Ordinal);
        texts[0].Text = combined;
        texts[0].Space = SpaceProcessingModeValues.Preserve;
        for (var index = 1; index < texts.Count; index++)
            texts[index].Text = "";
    }

    private static string ReadText(OpenXmlElement element) =>
        string.Concat(element.Descendants<Text>().Select(text => text.Text));
}