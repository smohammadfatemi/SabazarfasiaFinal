using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SabaWorkPortal.Data;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Finance;

[Authorize]
[RequestSizeLimit(256 * 1024)]
public sealed class AuditedReportReviewModel(
    ICompanyScope companyScope,
    MenuPermissionService menuPermissions) : PageModel
{
    private static readonly SemaphoreSlim SaveGate = new(1, 1);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    [BindProperty(SupportsGet = true)] public int FiscalYear { get; set; }
    [BindProperty(SupportsGet = true)] public string? ReportId { get; set; }
    [BindProperty] public string? Opinion { get; set; }
    [BindProperty] public string? ReviewerNote { get; set; }
    [BindProperty] public string? TotalAssets { get; set; }
    [BindProperty] public string? TotalAssetsPage { get; set; }
    [BindProperty] public string? NonCurrentAssets { get; set; }
    [BindProperty] public string? NonCurrentAssetsPage { get; set; }
    [BindProperty] public string? CurrentAssets { get; set; }
    [BindProperty] public string? CurrentAssetsPage { get; set; }
    [BindProperty] public string? TotalLiabilities { get; set; }
    [BindProperty] public string? TotalLiabilitiesPage { get; set; }
    [BindProperty] public string? CurrentLiabilities { get; set; }
    [BindProperty] public string? CurrentLiabilitiesPage { get; set; }
    [BindProperty] public string? TotalEquity { get; set; }
    [BindProperty] public string? TotalEquityPage { get; set; }
    [BindProperty] public string? NetSales { get; set; }
    [BindProperty] public string? NetSalesPage { get; set; }
    [BindProperty] public string? CostOfGoodsSold { get; set; }
    [BindProperty] public string? CostOfGoodsSoldPage { get; set; }
    [BindProperty] public string? GrossProfit { get; set; }
    [BindProperty] public string? GrossProfitPage { get; set; }
    [BindProperty] public string? OperatingProfit { get; set; }
    [BindProperty] public string? OperatingProfitPage { get; set; }
    [BindProperty] public string? NetProfit { get; set; }
    [BindProperty] public string? NetProfitPage { get; set; }

    public string? OriginalFileName { get; private set; }
    public int PageCount { get; private set; }
    public string? DocumentSha256 { get; private set; }
    public string? Notice { get; private set; }
    public string? Error { get; private set; }
    public int LatestVersion { get; private set; }
    public IReadOnlyDictionary<string, IReadOnlyList<string>> EvidenceLines { get; private set; } = new Dictionary<string, IReadOnlyList<string>>();
    public IReadOnlyDictionary<string, IReadOnlyList<AuditEvidenceCandidate>> EvidenceCandidates { get; private set; } = new Dictionary<string, IReadOnlyList<AuditEvidenceCandidate>>();
    public string? SuggestedOpinion { get; private set; }
    public IReadOnlyList<string> OpinionEvidenceLines { get; private set; } = [];

    private string YearRoot(int companyId) => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
        "SabaWorkPortal", "AuditedReports", companyId.ToString(), FiscalYear.ToString());

    private sealed record ReportMeta(string Id, int FiscalYear, string OriginalFileName, long SizeBytes,
        DateTime UploadedAtUtc, string Sha256, int Pages, int ExtractedCharacters, string ReadStatus);

    public sealed record AuditEvidenceCandidate(int Page, string Line, IReadOnlyList<string> Amounts);
    private sealed record Evidence(int Page, string? Note);
    private sealed record AuditSource(string Opinion, string Currency, string OriginalFileName,
        string DocumentSha256, string Reviewer, DateTime ReviewedAtUtc, string? ReviewerNote);
    private sealed record AuditReference(int FiscalYear, int Version, AuditSource Source,
        Dictionary<string, string> AuditedFigures, Dictionary<string, Evidence> Evidence);

    private static readonly (string Key, string Label)[] FigureDefinitions =
    [
        ("totalAssets", "جمع دارایی‌ها"),
        ("nonCurrentAssets", "دارایی‌های غیرجاری"),
        ("currentAssets", "دارایی‌های جاری"),
        ("totalLiabilities", "جمع بدهی‌ها"),
        ("currentLiabilities", "بدهی‌های جاری"),
        ("totalEquity", "حقوق مالکانه"),
        ("netSales", "فروش خالص"),
        ("costOfGoodsSold", "بهای تمام‌شده کالای فروش‌رفته"),
        ("grossProfit", "سود ناخالص"),
        ("operatingProfit", "سود عملیاتی"),
        ("netProfit", "سود خالص")
    ];

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct)) return Forbid();
        if (companyScope.CompanyId is not int companyId || companyId <= 0) return RedirectToPage("/Companies/Select");
        if (FiscalYear is < 1300 or > 1500 || !Guid.TryParseExact(ReportId, "N", out _)) return NotFound();
        if (!await LoadReportAsync(companyId, ct)) return NotFound();
        LatestVersion = GetLatestVersion(YearRoot(companyId));
        await LoadExistingReferenceAsync(companyId, ct);
        return Page();
    }

    public async Task<IActionResult> OnPostSaveAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct)) return Forbid();
        if (companyScope.CompanyId is not int companyId || companyId <= 0) return Forbid();
        if (FiscalYear is < 1300 or > 1500 || !Guid.TryParseExact(ReportId, "N", out _)) return NotFound();
        if (!await LoadReportAsync(companyId, ct)) return NotFound();

        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        var evidence = new Dictionary<string, Evidence>(StringComparer.Ordinal);
        foreach (var (key, label) in FigureDefinitions)
        {
            var raw = GetValue(key);
            if (!TryParseAmount(raw, out var amount))
                ModelState.AddModelError(key, $"مبلغ «{label}» را با رقم معتبر وارد کنید.");
            else
                values[key] = amount.ToString(CultureInfo.InvariantCulture);

            var pageRaw = GetPage(key);
            if (!int.TryParse(NormalizeDigits(pageRaw), NumberStyles.None, CultureInfo.InvariantCulture, out var page)
                || page < 1 || page > PageCount)
            {
                ModelState.AddModelError(key + "Page", $"شماره صفحه «{label}» باید بین ۱ و {PageCount} باشد.");
            }
            else
            {
                var pageCandidate = EvidenceCandidates.TryGetValue(key, out var candidates)
                    ? candidates.FirstOrDefault(x => x.Page == page) : null;
                if (pageCandidate is null && string.IsNullOrWhiteSpace(ReviewerNote))
                    ModelState.AddModelError(key + "Page", $"برای «{label}» در صفحه انتخابی سطر قابل تشخیص OCR پیدا نشد؛ PDF را دستی کنترل و یادداشت بازبین را تکمیل کنید.");
                evidence[key] = new Evidence(page, pageCandidate?.Line ?? "بازبینی دستی از روی PDF اصلی؛ سطر متناظر توسط OCR تشخیص داده نشد.");
            }
        }

        if (Opinion is not ("unqualified" or "qualified" or "adverse" or "disclaimer" or "not_included_in_this_file"))
            ModelState.AddModelError(nameof(Opinion), "نوع اظهارنظر حسابرس را انتخاب کنید.");
        if (ReviewerNote?.Length > 2000) ModelState.AddModelError(nameof(ReviewerNote), "یادداشت حداکثر ۲۰۰۰ نویسه است.");

        if (!ModelState.IsValid)
        {
            Error = "اطلاعات کامل یا معتبر نیست. مبلغ هر ۱۱ سرفصل و شماره صفحه آن را بررسی کنید.";
            LatestVersion = GetLatestVersion(YearRoot(companyId));
            return Page();
        }

        await SaveGate.WaitAsync(ct);
        try
        {
            var root = YearRoot(companyId);
            var versions = Path.Combine(root, "reference", "versions");
            Directory.CreateDirectory(versions);
            var activePath = Path.Combine(root, "reference", "audit-reference.json");
            var legacyBaseline = Path.Combine(versions, "audit-reference-v0000.json");
            if (System.IO.File.Exists(activePath) && !System.IO.File.Exists(legacyBaseline))
                System.IO.File.Copy(activePath, legacyBaseline, overwrite: false);
            var version = GetLatestVersion(root) + 1;
            var source = new AuditSource(Opinion!, "IRR", OriginalFileName!, DocumentSha256!,
                User.Identity?.Name ?? "unknown", DateTime.UtcNow, ReviewerNote?.Trim());
            var reference = new AuditReference(FiscalYear, version, source, values, evidence);
            var json = JsonSerializer.Serialize(reference, JsonOptions);
            var versionPath = Path.Combine(versions, $"audit-reference-v{version:D4}.json");
            await using (var versionStream = new FileStream(versionPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true))
            await using (var writer = new StreamWriter(versionStream, new UTF8Encoding(false)))
                await writer.WriteAsync(json.AsMemory(), ct);

            // Keep the current reader's stable path, while preserving every approved review version.
            var tempPath = activePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            await System.IO.File.WriteAllTextAsync(tempPath, json, new UTF8Encoding(false), ct);
            System.IO.File.Move(tempPath, activePath, overwrite: true);
            LatestVersion = version;
            Notice = $"نسخه بازبینی {version} ذخیره شد. ارقام با واحد ریال و ارجاع صفحه ثبت شدند؛ برای اعمال در تطبیق، به صفحه گزارش‌های حسابرسی برگردید.";
        }
        catch (IOException)
        {
            Error = "ذخیره نسخه بازبینی انجام نشد؛ نسخه قبلی مرجع بدون تغییر باقی ماند.";
        }
        finally { SaveGate.Release(); }

        return Page();
    }

    private static readonly Dictionary<string, string[]> FigureKeywords = new(StringComparer.Ordinal)
    {
        ["totalAssets"] = ["جمع دارایی", "مجموع دارایی"],
        ["nonCurrentAssets"] = ["دارایی‌های غیرجاری", "دارایی های غیرجاری", "دارایی ثابت"],
        ["currentAssets"] = ["دارایی‌های جاری", "دارایی های جاری"],
        ["totalLiabilities"] = ["جمع بدهی", "مجموع بدهی"],
        ["currentLiabilities"] = ["بدهی‌های جاری", "بدهی های جاری"],
        ["totalEquity"] = ["حقوق مالکانه", "حقوق صاحبان سهام"],
        ["netSales"] = ["فروش خالص", "درآمد عملیاتی", "درآمد حاصل از فروش"],
        ["costOfGoodsSold"] = ["بهای تمام‌شده", "بهای تمام شده", "قیمت تمام‌شده"],
        ["grossProfit"] = ["سود ناخالص"],
        ["operatingProfit"] = ["سود عملیاتی"],
        ["netProfit"] = ["سود خالص", "سود (زیان) خالص"]
    };

    private static List<(int Page, string Text)> GetPageLines(string text)
    {
        var lines = new List<(int Page, string Text)>();
        var currentPage = 0;
        foreach (var raw in text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            var line = raw.Trim();
            var marker = Regex.Match(line, @"^--- (?:OCR )?PAGE (\d+) ---$");
            if (marker.Success && int.TryParse(marker.Groups[1].Value, out var page))
            {
                currentPage = page;
                continue;
            }
            if (currentPage > 0 && line.Length > 0) lines.Add((currentPage, line));
        }
        return lines;
    }

    private static IReadOnlyDictionary<string, IReadOnlyList<string>> FindEvidenceLines(string text)
    {
        var lines = GetPageLines(text);
        return FigureKeywords.ToDictionary(
            item => item.Key,
            item => (IReadOnlyList<string>)lines
                .Where(line => item.Value.Any(keyword => line.Text.Contains(keyword, StringComparison.OrdinalIgnoreCase)))
                .Take(5)
                .Select(line => $"صفحه {line.Page}: {(line.Text.Length > 260 ? line.Text[..260] + "…" : line.Text)}")
                .ToArray(),
            StringComparer.Ordinal);
    }

    private static IReadOnlyDictionary<string, IReadOnlyList<AuditEvidenceCandidate>> FindEvidenceCandidates(string text)
    {
        var lines = GetPageLines(text);
        var amountPattern = new Regex(@"(?<![\p{L}\p{Nd}])[\(\-−]?\s*[\d۰-۹٠-٩][\d۰-۹٠-٩٬,\s]*(?:\.\d+)?\s*\)?", RegexOptions.Compiled);
        var result = new Dictionary<string, IReadOnlyList<AuditEvidenceCandidate>>(StringComparer.Ordinal);
        foreach (var (key, keywords) in FigureKeywords)
        {
            result[key] = lines
                .Where(line => keywords.Any(keyword => line.Text.Contains(keyword, StringComparison.OrdinalIgnoreCase)))
                .Take(5)
                .Select(line =>
                {
                    var amounts = amountPattern.Matches(line.Text).Select(match => NormalizeDigits(match.Value))
                        .Where(value => value.Count(char.IsDigit) >= 5)
                        .Distinct(StringComparer.Ordinal)
                        .Take(5)
                        .ToArray();
                    return new AuditEvidenceCandidate(line.Page,
                        line.Text.Length > 320 ? line.Text[..320] + "…" : line.Text, amounts);
                })
                .ToArray();
        }
        return result;
    }

    private static (string? Opinion, IReadOnlyList<string> Evidence) DetectOpinion(string text)
    {
        var lines = GetPageLines(text);
        var normalized = text.Replace('ي', 'ی').Replace('ك', 'ک').Replace('\u200c', ' ');
        string? opinion = null;
        if (normalized.Contains("اظهار نظر مشروط", StringComparison.Ordinal) || normalized.Contains("اظهارنظر مشروط", StringComparison.Ordinal))
            opinion = "qualified";
        else if (normalized.Contains("اظهار نظر مردود", StringComparison.Ordinal) || normalized.Contains("اظهارنظر مردود", StringComparison.Ordinal))
            opinion = "adverse";
        else if (normalized.Contains("عدم اظهار نظر", StringComparison.Ordinal) || normalized.Contains("عدم اظهارنظر", StringComparison.Ordinal))
            opinion = "disclaimer";
        else if (normalized.Contains("اظهار نظر مقبول", StringComparison.Ordinal) || normalized.Contains("اظهارنظر مقبول", StringComparison.Ordinal))
            opinion = "unqualified";

        var evidence = lines.Where(x => x.Text.Contains("اظهار", StringComparison.Ordinal)
                || x.Text.Contains("مبانی", StringComparison.Ordinal)
                || x.Text.Contains("مشروط", StringComparison.Ordinal))
            .Take(6)
            .Select(x => $"صفحه {x.Page}: {x.Text}")
            .ToArray();
        return (opinion, evidence);
    }

    private async Task<bool> LoadReportAsync(int companyId, CancellationToken ct)
    {
        var root = YearRoot(companyId);
        var metaPath = Path.Combine(root, ReportId! + ".json");
        var pdfPath = Path.Combine(root, ReportId! + ".pdf");
        if (!System.IO.File.Exists(metaPath) || !System.IO.File.Exists(pdfPath)) return false;
        try
        {
            var meta = JsonSerializer.Deserialize<ReportMeta>(await System.IO.File.ReadAllTextAsync(metaPath, ct), JsonOptions);
            if (meta is null || meta.Id != ReportId || meta.FiscalYear != FiscalYear) return false;
            OriginalFileName = meta.OriginalFileName;
            PageCount = meta.Pages;
            await using var stream = System.IO.File.OpenRead(pdfPath);
            DocumentSha256 = Convert.ToHexString(await SHA256.HashDataAsync(stream, ct));
            if (!string.Equals(DocumentSha256, meta.Sha256, StringComparison.OrdinalIgnoreCase)) return false;
            var textPath = Path.Combine(root, ReportId + ".txt");
            if (System.IO.File.Exists(textPath))
            {
                var extractedText = await System.IO.File.ReadAllTextAsync(textPath, ct);
                EvidenceLines = FindEvidenceLines(extractedText);
                EvidenceCandidates = FindEvidenceCandidates(extractedText);
                var detected = DetectOpinion(extractedText);
                SuggestedOpinion = detected.Opinion;
                OpinionEvidenceLines = detected.Evidence;
                if (string.IsNullOrWhiteSpace(Opinion) && SuggestedOpinion is not null)
                    Opinion = SuggestedOpinion;
            }
            return true;
        }
        catch { return false; }
    }

    private async Task LoadExistingReferenceAsync(int companyId, CancellationToken ct)
    {
        var path = Path.Combine(YearRoot(companyId), "reference", "audit-reference.json");
        if (!System.IO.File.Exists(path)) return;
        try
        {
            using var document = JsonDocument.Parse(await System.IO.File.ReadAllTextAsync(path, ct));
            var root = document.RootElement;
            if (!root.TryGetProperty("source", out var source) ||
                !source.TryGetProperty("documentSha256", out var hashElement) ||
                !string.Equals(hashElement.GetString(), DocumentSha256, StringComparison.OrdinalIgnoreCase))
            {
                Notice = "مرجع ثبت‌شده مربوط به PDF دیگری است؛ برای جلوگیری از انتقال اشتباه ارقام، فرم خالی بارگذاری شده است.";
                return;
            }

            if (source.TryGetProperty("opinion", out var opinion)) Opinion = opinion.GetString();
            if (source.TryGetProperty("reviewerNote", out var note)) ReviewerNote = note.GetString();
            if (root.TryGetProperty("auditedFigures", out var figures))
            {
                foreach (var (key, _) in FigureDefinitions)
                    if (figures.TryGetProperty(key, out var amount))
                        SetValue(key, amount.GetString());
            }
            if (root.TryGetProperty("evidence", out var evidence))
            {
                foreach (var (key, _) in FigureDefinitions)
                    if (evidence.TryGetProperty(key, out var item) &&
                        item.TryGetProperty("page", out var page) && page.TryGetInt32(out var pageNumber))
                        SetPage(key, pageNumber.ToString(CultureInfo.InvariantCulture));
            }
            Notice = $"مرجع بازبینی قبلی نسخه {LatestVersion} برای همین PDF بارگذاری شد؛ با ذخیره، نسخه جدیدی ایجاد می‌شود و نسخه قبلی حفظ خواهد شد.";
        }
        catch
        {
            Notice = "مرجع قبلی قابل پیش‌بارگذاری نبود؛ اطلاعات جدید را با کنترل مستقیم PDF ثبت کنید. فایل قبلی دست‌نخورده باقی مانده است.";
        }
    }

    private void SetValue(string key, string? value)
    {
        switch (key)
        {
            case "totalAssets": TotalAssets = value; break;
            case "nonCurrentAssets": NonCurrentAssets = value; break;
            case "currentAssets": CurrentAssets = value; break;
            case "totalLiabilities": TotalLiabilities = value; break;
            case "currentLiabilities": CurrentLiabilities = value; break;
            case "totalEquity": TotalEquity = value; break;
            case "netSales": NetSales = value; break;
            case "costOfGoodsSold": CostOfGoodsSold = value; break;
            case "grossProfit": GrossProfit = value; break;
            case "operatingProfit": OperatingProfit = value; break;
            case "netProfit": NetProfit = value; break;
        }
    }

    private void SetPage(string key, string value)
    {
        switch (key)
        {
            case "totalAssets": TotalAssetsPage = value; break;
            case "nonCurrentAssets": NonCurrentAssetsPage = value; break;
            case "currentAssets": CurrentAssetsPage = value; break;
            case "totalLiabilities": TotalLiabilitiesPage = value; break;
            case "currentLiabilities": CurrentLiabilitiesPage = value; break;
            case "totalEquity": TotalEquityPage = value; break;
            case "netSales": NetSalesPage = value; break;
            case "costOfGoodsSold": CostOfGoodsSoldPage = value; break;
            case "grossProfit": GrossProfitPage = value; break;
            case "operatingProfit": OperatingProfitPage = value; break;
            case "netProfit": NetProfitPage = value; break;
        }
    }

    private static int GetLatestVersion(string yearRoot)
    {
        var directory = Path.Combine(yearRoot, "reference", "versions");
        if (!Directory.Exists(directory)) return 0;
        return Directory.GetFiles(directory, "audit-reference-v*.json")
            .Select(Path.GetFileNameWithoutExtension)
            .Select(name => int.TryParse(name?["audit-reference-v".Length..], out var value) ? value : 0)
            .DefaultIfEmpty(0).Max();
    }

    public string? DisplayValue(string key) => GetValue(key);
    public string? DisplayPage(string key) => GetPage(key);

    private string? GetValue(string key) => key switch
    {
        "totalAssets" => TotalAssets, "nonCurrentAssets" => NonCurrentAssets, "currentAssets" => CurrentAssets,
        "totalLiabilities" => TotalLiabilities, "currentLiabilities" => CurrentLiabilities, "totalEquity" => TotalEquity,
        "netSales" => NetSales, "costOfGoodsSold" => CostOfGoodsSold, "grossProfit" => GrossProfit,
        "operatingProfit" => OperatingProfit, "netProfit" => NetProfit, _ => null
    };

    private string? GetPage(string key) => key switch
    {
        "totalAssets" => TotalAssetsPage, "nonCurrentAssets" => NonCurrentAssetsPage, "currentAssets" => CurrentAssetsPage,
        "totalLiabilities" => TotalLiabilitiesPage, "currentLiabilities" => CurrentLiabilitiesPage, "totalEquity" => TotalEquityPage,
        "netSales" => NetSalesPage, "costOfGoodsSold" => CostOfGoodsSoldPage, "grossProfit" => GrossProfitPage,
        "operatingProfit" => OperatingProfitPage, "netProfit" => NetProfitPage, _ => null
    };

    private static string NormalizeDigits(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        var builder = new StringBuilder(value.Length);
        foreach (var c in value.Trim())
            builder.Append(c switch
            {
                >= '۰' and <= '۹' => (char)('0' + c - '۰'),
                >= '٠' and <= '٩' => (char)('0' + c - '٠'),
                '٬' or ',' or ' ' or '\u00A0' => '\0',
                '−' => '-',
                _ => c
            });
        return builder.ToString().Replace("\0", "", StringComparison.Ordinal);
    }

    private static bool TryParseAmount(string? value, out decimal amount)
    {
        var normalized = NormalizeDigits(value);
        var negative = normalized.StartsWith('(') && normalized.EndsWith(')');
        if (negative) normalized = normalized[1..^1];
        if (normalized.Length == 0) { amount = 0; return false; }
        if (negative) normalized = "-" + normalized;
        return decimal.TryParse(normalized, NumberStyles.Number | NumberStyles.AllowLeadingSign,
            CultureInfo.InvariantCulture, out amount);
    }
}
