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
    decimal Total,
    IReadOnlyList<string>? TechnicalSpecificationValues = null);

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

    public static string AmountInPersianWords(decimal amount, string currencyCode)
    {
        if (amount < 0 || amount > 999_999_999_999_999_999m)
            throw new ArgumentOutOfRangeException(nameof(amount), "Amount is outside the supported range.");

        var whole = decimal.ToInt64(decimal.Truncate(amount));
        var fraction = (int)decimal.Round((amount - whole) * 100m, 0, MidpointRounding.AwayFromZero);
        if (fraction == 100)
        {
            whole = checked(whole + 1);
            fraction = 0;
        }

        var currency = currencyCode.Trim().ToUpperInvariant() switch
        {
            "IRR" => "ریال",
            "IRT" => "تومان",
            "" => "",
            _ => currencyCode.Trim().ToUpperInvariant()
        };
        var result = NumberToPersianWords(whole);
        if (fraction > 0)
            result += " و " + NumberToPersianWords(fraction) + " صدم";
        if (!string.IsNullOrWhiteSpace(currency))
            result += " " + currency;
        return result;
    }

    private static string NumberToPersianWords(long value)
    {
        string[] ones = ["", "یک", "دو", "سه", "چهار", "پنج", "شش", "هفت", "هشت", "نه"];
        string[] teens = ["ده", "یازده", "دوازده", "سیزده", "چهارده", "پانزده", "شانزده", "هفده", "هجده", "نوزده"];
        string[] tens = ["", "", "بیست", "سی", "چهل", "پنجاه", "شصت", "هفتاد", "هشتاد", "نود"];
        string[] hundreds = ["", "یکصد", "دویست", "سیصد", "چهارصد", "پانصد", "ششصد", "هفتصد", "هشتصد", "نهصد"];
        string[] scales = ["", "هزار", "میلیون", "میلیارد", "تریلیون", "کوادریلیون"];

        string UnderThousand(int number)
        {
            var parts = new List<string>();
            var h = number / 100;
            var rest = number % 100;
            if (h > 0) parts.Add(hundreds[h]);
            if (rest >= 10 && rest < 20) parts.Add(teens[rest - 10]);
            else
            {
                var t = rest / 10;
                var o = rest % 10;
                if (t > 0) parts.Add(tens[t]);
                if (o > 0) parts.Add(ones[o]);
            }
            return string.Join(" و ", parts);
        }

        if (value == 0) return "صفر";
        var groups = new List<string>();
        var scale = 0;
        while (value > 0)
        {
            var group = (int)(value % 1000);
            if (group > 0)
            {
                var words = UnderThousand(group);
                if (scale > 0) words += " " + scales[scale];
                groups.Insert(0, words);
            }
            value /= 1000;
            scale++;
        }
        return string.Join(" و ", groups);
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
                            {
                                ReplaceParagraph(paragraph, replacements);
                                ReplaceLegacyFields(paragraph, replacements);
                            }
                            var rowProperties = row.GetFirstChild<TableRowProperties>() ?? row.PrependChild(new TableRowProperties());
                            if (rowProperties.GetFirstChild<CantSplit>() is null)
                                rowProperties.AppendChild(new CantSplit());
                            table.InsertBefore(row, templateRow);
                        }
                        templateRow.Remove();
                    }

                    // Older company templates store their line-item cells as Word DOCPROPERTY fields.
                    // Expand that legacy row once per quotation line while preserving the original styling.
                    foreach (var templateRow in table.Elements<TableRow>()
                                 .Where(row => ReadFieldCodes(row).Any(IsLegacyLineField))
                                 .ToList())
                    {
                        foreach (var line in lines)
                        {
                            var replacements = new Dictionary<string, string>(fields, StringComparer.Ordinal);
                            foreach (var pair in LineFields(line))
                                replacements[pair.Key] = pair.Value;
                            var row = (TableRow)templateRow.CloneNode(true);
                            foreach (var paragraph in row.Descendants<Paragraph>())
                            {
                                ReplaceParagraph(paragraph, replacements);
                                ReplaceLegacyFields(paragraph, replacements);
                            }
                            var rowProperties = row.GetFirstChild<TableRowProperties>() ?? row.PrependChild(new TableRowProperties());
                            if (rowProperties.GetFirstChild<CantSplit>() is null)
                                rowProperties.AppendChild(new CantSplit());
                            table.InsertBefore(row, templateRow);
                        }
                        templateRow.Remove();
                    }
                }

                foreach (var paragraph in root.Descendants<Paragraph>())
                {
                    ReplaceParagraph(paragraph, fields);
                    ReplaceLegacyFields(paragraph, fields);
                }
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
                StyledParagraph("پیش‌فاکتور فروش", 34, true, "D94F58", JustificationValues.Center),
                StyledParagraph("شماره سند: {{DocumentNumber}}     تاریخ تنظیم: {{ExecutionDate}}     بازنگری: {{RevisionNumber}}", 20, true, "FFFFFF", JustificationValues.Center, "D94F58"),
                StyledParagraph("فروشنده: {{SellerName}}", 20, true, "3C3540", JustificationValues.Right),
                StyledParagraph("خریدار: {{CustomerName}}     موضوع: {{CustomerSubject}}", 18, true, "3C3540", JustificationValues.Right),
                StyledParagraph("مخاطب: {{BuyerContact}}     اعتبار پیشنهاد تا: {{ValidUntil}}     محل تنظیم: {{PlaceOfSigning}}", 18, false, "554B53", JustificationValues.Right),
                StyledParagraph("نشانی: {{SellerAddress}}     تلفن: {{SellerPhone}}     ایمیل: {{SellerEmail}}     وب‌سایت: {{SellerWebsite}}", 16, false, "554B53", JustificationValues.Right));

            var info = CreateTable();
            info.Append(CreateRow(
                Cell("مشخصات خریدار", true, "FFF0EF"),
                Cell("اطلاعات سند", true, "FFF0EF")));
            info.Append(CreateRow(
                Cell("نام خریدار: {{CustomerName}}\nمخاطب: {{BuyerContact}}", false),
                Cell("شماره: {{DocumentNumber}}\nتاریخ: {{IssueDate}}\nاعتبار: {{ValidUntil}}\nمحل تنظیم: {{PlaceOfSigning}}", false)));
            info.Append(CreateRow(
                Cell("اطلاعات بانکی فروشنده", true, "FFF0EF"),
                Cell("بانک: {{SellerBankName}}\nصاحب حساب: {{SellerAccountHolder}}\nشماره حساب / شبا: {{SellerBankAccount}}", false)));
            body.Append(info, StyledParagraph("شرح کالا، مواد و خدمات", 20, true, "D94F58", JustificationValues.Right));

            var items = CreateTable();
            var itemHeader = CreateRow(
                Cell("ردیف", true, "D94F58", "FFFFFF"),
                Cell("ماده / کالا و کد", true, "D94F58", "FFFFFF"),
                Cell("مشخصات / مدل", true, "D94F58", "FFFFFF"),
                Cell("مقدار / وزن", true, "D94F58", "FFFFFF"),
                Cell("قیمت واحد", true, "D94F58", "FFFFFF"),
                Cell("مبلغ کل", true, "D94F58", "FFFFFF"),
                Cell("ملاحظات", true, "D94F58", "FFFFFF"));
            itemHeader.PrependChild(new TableRowProperties(new TableHeader()));
            items.Append(itemHeader);
            items.Append(CreateRow(
                Cell("{{#Lines}}{{Line.Number}}", false),
                Cell("{{Line.ProductName}}\n{{Line.ProductCode}}", false),
                Cell("{{Line.TechnicalSpecifications}}\n{{Line.Description}}", false),
                Cell("{{Line.Quantity}} {{Line.Unit}}", false),
                Cell("{{Line.UnitPrice}}", false),
                Cell("{{Line.Total}}", false),
                Cell("{{Line.Remarks}}{{/Lines}}", false)));
            body.Append(items);

            var totals = CreateTable();
            totals.Append(CreateRow(Cell("جمع جزء", true, "EAF1F8"), Cell("{{Subtotal}} {{Currency}}", false)));
            totals.Append(CreateRow(Cell("جمع تخفیف", true, "EAF1F8"), Cell("{{DiscountTotal}} {{Currency}}", false)));
            totals.Append(CreateRow(Cell("مالیات و عوارض", true, "EAF1F8"), Cell("{{TaxTotal}} {{Currency}}", false)));
            totals.Append(CreateRow(Cell("هزینه‌های جانبی", true, "EAF1F8"), Cell("{{FeesTotal}} {{Currency}}", false)));
            totals.Append(CreateRow(Cell("مبلغ نهایی قابل پرداخت", true, "D94F58", "FFFFFF"), Cell("{{GrandTotal}} {{Currency}}", true, "D94F58", "FFFFFF")));
            totals.Append(CreateRow(Cell("مبلغ نهایی به حروف", true, "FFF0EF"), Cell("{{GrandTotalWords}}", false)));
            body.Append(StyledParagraph("خلاصه مالی", 20, true, "17365D", JustificationValues.Right), totals,
                StyledParagraph("شرایط پرداخت: {{PaymentTerms}}", 18, false, "333333", JustificationValues.Right),
                StyledParagraph("زمان تحویل: {{DeliveryTerms}}     زمان آماده‌سازی: {{ProductionLeadTimeDays}} روز", 18, false, "333333", JustificationValues.Right),
                StyledParagraph("شرایط پذیرش کالا: {{AcceptanceTerms}}", 18, false, "333333", JustificationValues.Right),
                StyledParagraph("توضیحات و تعهدات: {{CommercialNotes}}", 18, false, "333333", JustificationValues.Right),
                StyledParagraph("امضای مجاز فروشنده: ........................................     امضای خریدار: ........................................", 18, true, "3C3540", JustificationValues.Right),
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
            var props = new TableCellProperties(new TableCellVerticalAlignment { Val = TableVerticalAlignmentValues.Center });
            if (!string.IsNullOrEmpty(fill))
                props.Append(new Shading { Val = ShadingPatternValues.Clear, Fill = fill });
            cell.Append(props);
            return cell;
        }
    }

    private static Dictionary<string, string> LineFields(QuotationDocumentLine line)
    {
        var fields = new Dictionary<string, string>(StringComparer.Ordinal)
        {
        ["Line.Number"] = line.Number.ToString(Invariant),
        ["Line.ProductGroup"] = line.ProductGroup,
        ["Line.Remarks"] = line.Description,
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
        ["Line.Total"] = line.Total.ToString("N2", Invariant),
        // Legacy DOCPROPERTY aliases used by the uploaded Persian quotation templates.
        ["DisplayIndex"] = line.Number.ToString(Invariant),
        ["DisplayIndexInt"] = line.Number.ToString(Invariant),
        ["Serial"] = line.ProductCode,
        ["ProductNumber"] = line.ProductCode,
        ["Name"] = line.ProductName,
        ["NameDescription"] = string.IsNullOrWhiteSpace(line.Description)
            ? line.ProductName : line.ProductName + " - " + line.Description,
        ["Count"] = line.Quantity.ToString("N2", Invariant),
        ["CountInt"] = line.Quantity.ToString("N0", Invariant),
        ["ProductUnitType"] = line.Unit,
        ["BaseUnitPriceComma"] = line.UnitPrice.ToString("N0", Invariant),
        ["BaseUnitPriceCommaInt"] = line.UnitPrice.ToString("N0", Invariant),
        ["TotalUnitPriceComma"] = (line.Quantity * line.UnitPrice).ToString("N0", Invariant),
        ["TotalValueCommaInt"] = (line.Quantity * line.UnitPrice).ToString("N0", Invariant),
        ["DiscountCommaInt"] = line.Discount.ToString("N0", Invariant),
        ["TotalDiscountInt"] = line.Discount.ToString("N0", Invariant),
        ["FinalPriceWithDiscountInt"] = (line.Quantity * line.UnitPrice - line.Discount).ToString("N0", Invariant),
        ["TotalTaxInt"] = line.Tax.ToString("N0", Invariant),
        ["TotalTollCommaInt"] = line.Fees.ToString("N0", Invariant),
        ["VatComma"] = line.Tax.ToString("N0", Invariant),
        ["FinalPriceWithDiscountAndTaxInt"] = line.Total.ToString("N0", Invariant),
        ["FinalValueComma"] = line.Total.ToString("N0", Invariant),
        ["FinalValueLetter"] = AmountInPersianWords(line.Total, ""),
        ["CrmProperty19"] = line.ProductGroup,
        ["CrmProperty20"] = line.Description
        };

        var specifications = line.TechnicalSpecificationValues ?? [];
        for (var index = 0; index < LegacySpecificationPropertyOrder.Length; index++)
            fields["CrmProperty" + LegacySpecificationPropertyOrder[index]] =
                index < specifications.Count ? specifications[index] : "";

        return fields;
    }

    private static readonly string[] LegacySpecificationPropertyOrder =
        ["15", "16", "0", "18", "3", "4", "5", "6", "7", "8", "9", "17", "21", "22", "23", "24"];

    private static bool IsLegacyLineField(string instruction)
    {
        var name = ReadDocPropertyName(instruction);
        return name is not null && name is
            "DisplayIndex" or "DisplayIndexInt" or "Serial" or "ProductNumber" or
            "Name" or "NameDescription" or "Count" or "CountInt" or "ProductUnitType" or
            "BaseUnitPriceComma" or "BaseUnitPriceCommaInt" or "TotalUnitPriceComma" or
            "TotalValueCommaInt" or "DiscountCommaInt" or "TotalDiscountInt" or
            "FinalPriceWithDiscountInt" or "TotalTaxInt" or "TotalTollCommaInt" or
            "VatComma" or "FinalPriceWithDiscountAndTaxInt" or "FinalValueComma" or "FinalValueLetter";
    }

    private static IEnumerable<string> ReadFieldCodes(OpenXmlElement element) =>
        element.Descendants<FieldCode>().Select(code => code.Text ?? "");

    private static string? ReadDocPropertyName(string instruction)
    {
        var value = instruction.Trim();
        if (!value.StartsWith("DOCPROPERTY", StringComparison.OrdinalIgnoreCase))
            return null;

        value = value["DOCPROPERTY".Length..].TrimStart();
        if (value.StartsWith('"'))
        {
            var end = value.IndexOf('"', 1);
            return end > 1 ? value[1..end] : null;
        }

        var parts = value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return null;
        if (parts[0].Equals("CrmProperty", StringComparison.OrdinalIgnoreCase) &&
            parts.Length > 1 && int.TryParse(parts[1], out var propertyNumber))
            return "CrmProperty" + propertyNumber.ToString(Invariant);
        return parts[0];
    }

    private static void ReplaceLegacyFields(Paragraph paragraph, IReadOnlyDictionary<string, string> fields)
    {
        foreach (var simpleField in paragraph.Descendants<SimpleField>().ToList())
        {
            var name = ReadDocPropertyName(simpleField.Instruction?.Value ?? "");
            if (name is null || !fields.TryGetValue(name, out var value)) continue;
            var resultTexts = simpleField.Descendants<Text>().ToList();
            if (resultTexts.Count == 0)
                simpleField.AppendChild(new Run(new Text(value) { Space = SpaceProcessingModeValues.Preserve }));
            else
            {
                resultTexts[0].Text = value ?? "";
                resultTexts[0].Space = SpaceProcessingModeValues.Preserve;
                foreach (var extra in resultTexts.Skip(1)) extra.Text = "";
            }
        }

        var inField = false;
        var inResult = false;
        var instruction = new System.Text.StringBuilder();
        var resultTextsForField = new List<Text>();
        foreach (var child in paragraph.Descendants<Run>().SelectMany(run => run.ChildElements).ToList())
        {
            if (child is FieldChar fieldChar)
            {
                var type = fieldChar.FieldCharType?.Value;
                if (type == FieldCharValues.Begin)
                {
                    inField = true;
                    inResult = false;
                    instruction.Clear();
                    resultTextsForField.Clear();
                }
                else if (type == FieldCharValues.Separate && inField)
                    inResult = true;
                else if (type == FieldCharValues.End && inField)
                {
                    var name = ReadDocPropertyName(instruction.ToString());
                    if (inResult && name is not null && fields.TryGetValue(name, out var value))
                    {
                        if (resultTextsForField.Count == 0)
                        {
                            var run = fieldChar.Parent as Run;
                            run?.InsertBeforeSelf(new Run(new Text(value ?? "")
                                { Space = SpaceProcessingModeValues.Preserve }));
                        }
                        else
                        {
                            resultTextsForField[0].Text = value ?? "";
                            resultTextsForField[0].Space = SpaceProcessingModeValues.Preserve;
                            foreach (var extra in resultTextsForField.Skip(1)) extra.Text = "";
                        }
                    }
                    inField = false;
                    inResult = false;
                }
            }
            else if (child is FieldCode fieldCode && inField && !inResult)
                instruction.Append(fieldCode.Text);
            else if (child is Text text && inField && inResult)
                resultTextsForField.Add(text);
        }
    }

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