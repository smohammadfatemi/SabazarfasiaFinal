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
            var body = new Body();
            var section = new SectionProperties(
                new PageSize { Width = 11906, Height = 16838 },
                new PageMargin { Top = 620, Right = 620, Bottom = 620, Left = 620, Header = 300, Footer = 300, Gutter = 0 });
            body.Append(
                StyledParagraph("پیش‌فاکتور فروش", 32, true, "17365D", JustificationValues.Center),
                StyledParagraph("شماره: {{DocumentNumber}}     تاریخ صدور: {{IssueDate}}     بازنگری: {{RevisionNumber}}", 20, true, "FFFFFF", JustificationValues.Center, "17365D"),
                StyledParagraph("فروشنده: نام و مشخصات شرکت خود را در این قسمت وارد کنید", 18, true, "17365D", JustificationValues.Right),
                StyledParagraph("خریدار: {{CustomerName}}     موضوع: {{CustomerSubject}}", 18, true, "17365D", JustificationValues.Right),
                StyledParagraph("مخاطب: {{BuyerContact}}     اعتبار پیشنهاد تا: {{ValidUntil}}", 18, false, "333333", JustificationValues.Right));

            var info = CreateTable();
            info.Append(CreateRow(
                Cell("مشخصات خریدار", true, "D9EAF7"),
                Cell("اطلاعات پیش‌فاکتور", true, "D9EAF7")));
            info.Append(CreateRow(
                Cell("نام مشتری: {{CustomerName}}\nمخاطب: {{BuyerContact}}", false),
                Cell("شماره: {{DocumentNumber}}\nتاریخ: {{IssueDate}}\nاعتبار: {{ValidUntil}}", false)));
            body.Append(info, StyledParagraph("شرح اقلام و خدمات", 20, true, "17365D", JustificationValues.Right));

            var items = CreateTable();
            items.Append(CreateRow(
                Cell("ردیف", true, "17365D", "FFFFFF"),
                Cell("شرح کالا / کد", true, "17365D", "FFFFFF"),
                Cell("مشخصات فنی", true, "17365D", "FFFFFF"),
                Cell("واحد", true, "17365D", "FFFFFF"),
                Cell("تعداد", true, "17365D", "FFFFFF"),
                Cell("قیمت واحد", true, "17365D", "FFFFFF"),
                Cell("تخفیف", true, "17365D", "FFFFFF"),
                Cell("مبلغ کل", true, "17365D", "FFFFFF")));
            items.Append(CreateRow(
                Cell("{{#Lines}}{{Line.Number}}", false),
                Cell("{{Line.ProductName}}\n{{Line.ProductCode}}", false),
                Cell("{{Line.TechnicalSpecifications}}\n{{Line.Description}}", false),
                Cell("{{Line.Unit}}", false),
                Cell("{{Line.Quantity}}", false),
                Cell("{{Line.UnitPrice}}", false),
                Cell("{{Line.Discount}}", false),
                Cell("{{Line.Total}}{{/Lines}}", false)));
            body.Append(items);

            var totals = CreateTable();
            totals.Append(CreateRow(Cell("جمع جزء", true, "EAF1F8"), Cell("{{Subtotal}} {{Currency}}", false)));
            totals.Append(CreateRow(Cell("جمع تخفیف", true, "EAF1F8"), Cell("{{DiscountTotal}} {{Currency}}", false)));
            totals.Append(CreateRow(Cell("مالیات و عوارض", true, "EAF1F8"), Cell("{{TaxTotal}} {{Currency}}", false)));
            totals.Append(CreateRow(Cell("هزینه‌های جانبی", true, "EAF1F8"), Cell("{{FeesTotal}} {{Currency}}", false)));
            totals.Append(CreateRow(Cell("مبلغ نهایی قابل پرداخت", true, "17365D", "FFFFFF"), Cell("{{GrandTotal}} {{Currency}}", true, "17365D", "FFFFFF")));
            body.Append(StyledParagraph("خلاصه مالی", 20, true, "17365D", JustificationValues.Right), totals,
                StyledParagraph("شرایط پرداخت: {{PaymentTerms}}", 18, false, "333333", JustificationValues.Right),
                StyledParagraph("شرایط تحویل: {{DeliveryTerms}}     زمان آماده‌سازی: {{ProductionLeadTimeDays}} روز", 18, false, "333333", JustificationValues.Right),
                StyledParagraph("توضیحات و تعهدات: {{CommercialNotes}}", 18, false, "333333", JustificationValues.Right),
                StyledParagraph("این سند پیش‌فاکتور است و صدور آن به‌تنهایی به منزله دریافت وجه یا تأیید سفارش نیست.", 16, false, "666666", JustificationValues.Center),
                section);

            main.Document = new Document(body);
            main.Document.Save();
        }
        return stream.ToArray();

        static Paragraph StyledParagraph(string value, int halfPoints, bool bold, string color,
            JustificationValues alignment, string? fill = null)
        {
            var properties = new ParagraphProperties(
                new BiDi(),
                new Justification { Val = alignment },
                new SpacingBetweenLines { Before = "80", After = "80" });
            var runProperties = new RunProperties(
                new RunFonts { Ascii = "B Nazanin", HighAnsi = "B Nazanin", ComplexScript = "B Nazanin" },
                new FontSize { Val = halfPoints.ToString(Invariant) },
                new Color { Val = color });
            if (bold) runProperties.Append(new Bold());
            if (!string.IsNullOrEmpty(fill))
                properties.Append(new Shading { Val = ShadingPatternValues.Clear, Fill = fill });
            return new Paragraph(properties, new Run(runProperties, new Text(value) { Space = SpaceProcessingModeValues.Preserve }));
        }

        static Table CreateTable() => new(
            new TableProperties(
                new TableWidth { Width = "5000", Type = TableWidthUnitValues.Pct },
                new TableLayout { Type = TableLayoutValues.Fixed },
                new TableBorders(
                    new TopBorder { Val = BorderValues.Single, Size = 8, Color = "52677D" },
                    new BottomBorder { Val = BorderValues.Single, Size = 8, Color = "52677D" },
                    new LeftBorder { Val = BorderValues.Single, Size = 8, Color = "52677D" },
                    new RightBorder { Val = BorderValues.Single, Size = 8, Color = "52677D" },
                    new InsideHorizontalBorder { Val = BorderValues.Single, Size = 5, Color = "AAB7C4" },
                    new InsideVerticalBorder { Val = BorderValues.Single, Size = 5, Color = "AAB7C4" })));

        static TableRow CreateRow(params TableCell[] cells) => new(cells);

        static TableCell Cell(string value, bool bold, string? fill = null, string color = "222222")
        {
            var runProperties = new RunProperties(
                new RunFonts { Ascii = "B Nazanin", HighAnsi = "B Nazanin", ComplexScript = "B Nazanin" },
                new FontSize { Val = "18" }, new Color { Val = color });
            if (bold) runProperties.Append(new Bold());
            var paragraph = new Paragraph(
                new ParagraphProperties(new BiDi(), new Justification { Val = JustificationValues.Center },
                    new SpacingBetweenLines { Before = "70", After = "70" }),
                new Run(runProperties, new Text(value) { Space = SpaceProcessingModeValues.Preserve }));
            var cell = new TableCell(paragraph);
            var props = new TableCellProperties(new TableCellVerticalAlignment { Val = TableCellVerticalAlignmentValues.Center });
            if (!string.IsNullOrEmpty(fill))
                props.Append(new Shading { Val = ShadingPatternValues.Clear, Fill = fill });
            cell.Append(props);
            return cell;
        }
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