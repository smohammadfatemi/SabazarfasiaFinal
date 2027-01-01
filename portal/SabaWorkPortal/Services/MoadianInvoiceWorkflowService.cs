using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using TaxCollectData.Library.Dto;
using TaxCollectData.Library.Factories;

namespace SabaWorkPortal.Services;

public sealed record MoadianQueueItem(
    int SalesOrderId,
    string OrderNumber,
    string CustomerName,
    string CurrencyCode,
    decimal Total,
    string OrderStatus,
    bool CanSend,
    IReadOnlyList<string> Blockers,
    bool CanSimulate,
    IReadOnlyList<string> SimulationBlockers,
    string? SubmissionStatus,
    string? TaxId,
    string? ExternalUid,
    string? ReferenceNumber);

public sealed record MoadianHistoryItem(
    int Id,
    int SalesOrderId,
    string OrderNumber,
    string TaxId,
    string Status,
    string? ExternalStatus,
    string? ExternalUid,
    string? ReferenceNumber,
    string? LastErrorCode,
    string? LastErrorMessage,
    DateTime UpdatedAtUtc,
    DateTime? LastInquiryAtUtc);

public sealed record MoadianProductMappingItem(
    int Id,
    string ProductCode,
    string StandardProductServiceId,
    string MeasurementUnitCode,
    decimal VatRatePercent,
    bool IsActive);

public sealed record MoadianUnmappedProduct(
    string ProductCode,
    string ProductName,
    string Unit);

public interface IMoadianInvoiceWorkflowService
{
    Task<IReadOnlyList<MoadianQueueItem>> GetQueueAsync(int companyId, CancellationToken ct = default);
    Task<IReadOnlyList<MoadianHistoryItem>> GetHistoryAsync(int companyId, CancellationToken ct = default);
    Task<IReadOnlyList<MoadianProductMappingItem>> GetProductMappingsAsync(int companyId, CancellationToken ct = default);
    Task<IReadOnlyList<MoadianUnmappedProduct>> GetUnmappedProductsAsync(int companyId, CancellationToken ct = default);
    Task UpsertProductMappingAsync(int companyId, string userId, string productCode, string standardProductServiceId,
        string measurementUnitCode, decimal vatRatePercent, CancellationToken ct = default);
    Task<MoadianInvoiceSubmission> SendSalesOrderAsync(int companyId, int salesOrderId, string userId, CancellationToken ct = default);
    Task<MoadianInvoiceSubmission> SimulateSalesOrderAsync(int companyId, int salesOrderId, string userId, CancellationToken ct = default);
    Task<MoadianInvoiceSubmission> InquireAsync(int companyId, int submissionId, string userId, CancellationToken ct = default);
}

/// <summary>
/// Tenant-scoped workflow between approved portal sales orders and the taxpayer API.
/// Local SKU values are never treated as tax product/service IDs; explicit mappings are required.
/// </summary>
public sealed class MoadianInvoiceWorkflowService(
    PortalDbContext db,
    IMoadianInvoiceSubmissionService taxApi,
    IOptions<MoadianOptions> options) : IMoadianInvoiceWorkflowService
{
    private const string StatusPrepared = "Prepared";
    private const string StatusSubmitted = "Submitted";
    private const string StatusAccepted = "Accepted";
    private const string StatusRejected = "Rejected";
    private const string StatusUnknown = "Unknown";
    private const string StatusFailed = "Failed";
    private const string StatusProcessing = "Processing";
    private const string StatusSimulation = "Simulation";

    private readonly MoadianOptions _options = options.Value;

    internal static bool CanSimulateStatus(string? status) =>
        string.IsNullOrWhiteSpace(status) || status == StatusSimulation;

    internal static bool CanSubmitLiveStatus(string? status) =>
        string.IsNullOrWhiteSpace(status) || status is StatusFailed or StatusSimulation;

    internal static void EnsureExternalInquiryAllowed(MoadianInvoiceSubmission submission)
    {
        if (submission.Status == StatusSimulation ||
            submission.TaxId.StartsWith("SIM-", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("این سابقه فقط آزمون داخلی است و شناسه آن در سامانه مؤدیان وجود ندارد؛ استعلام خارجی انجام نمی‌شود.");
    }

    public async Task<IReadOnlyList<MoadianQueueItem>> GetQueueAsync(int companyId, CancellationToken ct = default)
    {
        EnsureCompany(companyId);
        var orders = await db.SalesOrders.AsNoTracking()
            .Include(x => x.Customer)
            .Include(x => x.Lines)
            .Where(x => x.CompanyId == companyId &&
                (x.Status == SalesOrderStatus.Confirmed || x.Status == SalesOrderStatus.Delivered))
            .OrderByDescending(x => x.OrderDateUtc)
            .Take(200)
            .ToListAsync(ct);

        if (orders.Count == 0) return Array.Empty<MoadianQueueItem>();

        var customerIds = orders.Select(x => x.CustomerId).Distinct().ToArray();
        var profiles = await db.CrmCustomerProfiles.AsNoTracking()
            .Where(x => x.CompanyId == companyId && customerIds.Contains(x.CustomerId))
            .ToDictionaryAsync(x => x.CustomerId, ct);

        var productCodes = orders.SelectMany(x => x.Lines).Select(x => x.ProductCode)
            .Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().ToArray();
        var mappings = await db.MoadianProductMappings.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.IsActive && productCodes.Contains(x.ProductCode))
            .ToDictionaryAsync(x => x.ProductCode, StringComparer.Ordinal, ct);

        var orderIds = orders.Select(x => x.Id).ToArray();
        var submissions = await db.MoadianInvoiceSubmissions.AsNoTracking()
            .Where(x => x.CompanyId == companyId && orderIds.Contains(x.SalesOrderId))
            .ToDictionaryAsync(x => x.SalesOrderId, ct);

        return orders.Select(order =>
        {
            profiles.TryGetValue(order.CustomerId, out var profile);
            var blockers = ValidateOrder(order, profile, mappings);
            var simulationBlockers = ValidateOrder(order, profile, mappings, requireLiveConfiguration: false);
            submissions.TryGetValue(order.Id, out var submission);
            if (submission is not null && !CanSubmitLiveStatus(submission.Status))
                blockers.Add("برای این سفارش سابقه ارسال ثبت شده است؛ ابتدا وضعیت واقعی آن را استعلام کنید.");
            if (submission is not null && !CanSimulateStatus(submission.Status))
                simulationBlockers.Add("برای این سفارش سابقه ارسال واقعی وجود دارد؛ آزمون داخلی روی آن اجرا نمی‌شود.");
            return new MoadianQueueItem(
                order.Id,
                order.OrderNumber,
                order.Customer?.Organization is { Length: > 0 } organization ? organization : order.Customer?.Name ?? "-",
                order.CurrencyCode,
                order.GrandTotal,
                order.Status.ToString(),
                blockers.Count == 0,
                blockers,
                CanSimulateStatus(submission?.Status) && simulationBlockers.Count == 0,
                simulationBlockers,
                submission?.Status,
                submission?.TaxId,
                submission?.ExternalUid,
                submission?.ReferenceNumber);
        }).ToArray();
    }

    public async Task<IReadOnlyList<MoadianHistoryItem>> GetHistoryAsync(int companyId, CancellationToken ct = default)
    {
        EnsureCompany(companyId);
        return await (from submission in db.MoadianInvoiceSubmissions.AsNoTracking()
            join order in db.SalesOrders.AsNoTracking()
                on new { submission.CompanyId, SalesOrderId = submission.SalesOrderId }
                equals new { order.CompanyId, SalesOrderId = order.Id }
            where submission.CompanyId == companyId
            orderby submission.UpdatedAtUtc descending
            select new MoadianHistoryItem(
                submission.Id,
                submission.SalesOrderId,
                order.OrderNumber,
                submission.TaxId,
                submission.Status,
                submission.ExternalStatus,
                submission.ExternalUid,
                submission.ReferenceNumber,
                submission.LastErrorCode,
                submission.LastErrorMessage,
                submission.UpdatedAtUtc,
                submission.LastInquiryAtUtc))
            .Take(100)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<MoadianProductMappingItem>> GetProductMappingsAsync(int companyId, CancellationToken ct = default)
    {
        EnsureCompany(companyId);
        return await db.MoadianProductMappings.AsNoTracking()
            .Where(x => x.CompanyId == companyId)
            .OrderBy(x => x.ProductCode)
            .Select(x => new MoadianProductMappingItem(
                x.Id, x.ProductCode, x.StandardProductServiceId, x.MeasurementUnitCode, x.VatRatePercent, x.IsActive))
            .Take(300)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<MoadianUnmappedProduct>> GetUnmappedProductsAsync(int companyId, CancellationToken ct = default)
    {
        EnsureCompany(companyId);
        var rows = await (from line in db.SalesOrderLines.AsNoTracking()
            join order in db.SalesOrders.AsNoTracking()
                on new { line.CompanyId, SalesOrderId = line.SalesOrderId }
                equals new { order.CompanyId, SalesOrderId = order.Id }
            where line.CompanyId == companyId &&
                (order.Status == SalesOrderStatus.Confirmed || order.Status == SalesOrderStatus.Delivered)
            orderby line.ProductCode
            select new { line.ProductCode, line.ProductNameSnapshot, line.Unit })
            .Take(1000)
            .ToListAsync(ct);

        var codes = rows.Select(x => x.ProductCode).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().ToArray();
        var mapped = await db.MoadianProductMappings.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.IsActive && codes.Contains(x.ProductCode))
            .Select(x => x.ProductCode)
            .ToListAsync(ct);
        var mappedSet = mapped.ToHashSet(StringComparer.Ordinal);

        return rows.Where(x => !mappedSet.Contains(x.ProductCode))
            .GroupBy(x => x.ProductCode, StringComparer.Ordinal)
            .Select(group => new MoadianUnmappedProduct(
                group.Key,
                group.First().ProductNameSnapshot,
                group.First().Unit))
            .Take(200)
            .ToArray();
    }

    public async Task UpsertProductMappingAsync(
        int companyId,
        string userId,
        string productCode,
        string standardProductServiceId,
        string measurementUnitCode,
        decimal vatRatePercent,
        CancellationToken ct = default)
    {
        EnsureCompany(companyId);
        if (string.IsNullOrWhiteSpace(userId))
            throw new InvalidOperationException("شناسه کاربر معتبر نیست.");

        productCode = (productCode ?? string.Empty).Trim();
        standardProductServiceId = (standardProductServiceId ?? string.Empty).Trim();
        measurementUnitCode = (measurementUnitCode ?? string.Empty).Trim();

        if (productCode.Length is < 1 or > 64)
            throw new ArgumentException("کد داخلی کالا معتبر نیست.", nameof(productCode));
        if (!Regex.IsMatch(standardProductServiceId, "^[0-9]{13}$", RegexOptions.CultureInvariant))
            throw new ArgumentException("شناسه کالا/خدمت باید دقیقاً ۱۳ رقم و مطابق فهرست سازمان امور مالیاتی باشد.", nameof(standardProductServiceId));
        if (!Regex.IsMatch(measurementUnitCode, "^[0-9]{3,8}$", RegexOptions.CultureInvariant))
            throw new ArgumentException("کد واحد اندازه‌گیری باید عددی و بین ۳ تا ۸ رقم باشد.", nameof(measurementUnitCode));
        if (vatRatePercent is < 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(vatRatePercent), "نرخ مالیات باید بین صفر تا صد باشد.");

        var now = DateTime.UtcNow;
        var mapping = await db.MoadianProductMappings
            .SingleOrDefaultAsync(x => x.CompanyId == companyId && x.ProductCode == productCode, ct);
        if (mapping is null)
        {
            mapping = new MoadianProductMapping
            {
                CompanyId = companyId,
                ProductCode = productCode,
                CreatedByUserId = userId,
                CreatedAtUtc = now
            };
            db.MoadianProductMappings.Add(mapping);
        }

        mapping.StandardProductServiceId = standardProductServiceId;
        mapping.MeasurementUnitCode = measurementUnitCode;
        mapping.VatRatePercent = vatRatePercent;
        mapping.IsActive = true;
        mapping.UpdatedByUserId = userId;
        mapping.UpdatedAtUtc = now;
        await db.SaveChangesAsync(ct);
    }

    public async Task<MoadianInvoiceSubmission> SendSalesOrderAsync(
        int companyId,
        int salesOrderId,
        string userId,
        CancellationToken ct = default)
    {
        EnsureCompany(companyId);
        if (string.IsNullOrWhiteSpace(userId))
            throw new InvalidOperationException("شناسه کاربر معتبر نیست.");

        var order = await db.SalesOrders
            .Include(x => x.Customer)
            .Include(x => x.Lines)
            .SingleOrDefaultAsync(x => x.CompanyId == companyId && x.Id == salesOrderId, ct)
            ?? throw new KeyNotFoundException("سفارش فروش پیدا نشد.");

        if (order.Status is not (SalesOrderStatus.Confirmed or SalesOrderStatus.Delivered))
            throw new InvalidOperationException("فقط سفارش تأییدشده یا تحویل‌شده قابل صدور صورتحساب است.");

        var existing = await db.MoadianInvoiceSubmissions
            .SingleOrDefaultAsync(x => x.CompanyId == companyId && x.SalesOrderId == salesOrderId, ct);
        if (existing is not null && !CanSubmitLiveStatus(existing.Status))
            throw new InvalidOperationException("برای این سفارش قبلاً درخواست ارسال واقعی ثبت شده است؛ ابتدا استعلام وضعیت را انجام دهید.");

        var profile = await db.CrmCustomerProfiles.AsNoTracking()
            .SingleOrDefaultAsync(x => x.CompanyId == companyId && x.CustomerId == order.CustomerId, ct);
        var codes = order.Lines.Select(x => x.ProductCode).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().ToArray();
        var mappings = await db.MoadianProductMappings.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.IsActive && codes.Contains(x.ProductCode))
            .ToDictionaryAsync(x => x.ProductCode, StringComparer.Ordinal, ct);

        var blockers = ValidateOrder(order, profile, mappings);
        if (blockers.Count > 0)
            throw new InvalidOperationException(string.Join(" | ", blockers));

        var taxId = new TaxIdProviderFactory().Create().GenerateTaxId(
            _options.MemoryId.Trim(),
            order.Id,
            DateTime.SpecifyKind(order.OrderDateUtc, DateTimeKind.Utc));
        if (string.IsNullOrWhiteSpace(taxId))
            throw new InvalidOperationException("ساخت شناسه مالیاتی صورتحساب ناموفق بود.");

        var invoice = BuildInvoice(order, profile!, mappings, taxId);
        var now = DateTime.UtcNow;
        MoadianInvoiceSubmission submission;
        if (existing is null)
        {
            submission = new MoadianInvoiceSubmission
            {
                CompanyId = companyId,
                SalesOrderId = order.Id,
                TaxId = taxId,
                CreatedByUserId = userId,
                CreatedAtUtc = now
            };
            db.MoadianInvoiceSubmissions.Add(submission);
        }
        else
        {
            submission = existing;
            submission.TaxId = taxId;
            submission.LastErrorCode = null;
            submission.LastErrorMessage = null;
            submission.ExternalUid = null;
            submission.ReferenceNumber = null;
            submission.ExternalStatus = null;
            submission.Article6Status = null;
            submission.SubmittedAtUtc = null;
            submission.LastInquiryAtUtc = null;
        }

        var previousStatus = existing?.Status;
        submission.Status = StatusPrepared;
        submission.UpdatedAtUtc = now;
        db.MoadianInvoiceEvents.Add(NewEvent(companyId, submission, userId, "Prepared", previousStatus, StatusPrepared,
            "صورتحساب از سفارش تأییدشده آماده شد."));
        await db.SaveChangesAsync(ct);

        try
        {
            var responses = await taxApi.SendAsync([invoice], ct);
            var response = responses.FirstOrDefault();
            if (response is null)
            {
                submission.Status = StatusUnknown;
                submission.LastErrorMessage = "پاسخ قابل تطبیق برای صورتحساب از سرویس دریافت نشد؛ از ارسال مجدد خودداری کنید و استعلام بگیرید.";
            }
            else
            {
                submission.ExternalUid = response.Uid;
                submission.ReferenceNumber = response.ReferenceNumber;
                submission.Status = !string.IsNullOrWhiteSpace(response.Uid) || !string.IsNullOrWhiteSpace(response.ReferenceNumber)
                    ? StatusSubmitted
                    : StatusUnknown;
                submission.LastErrorMessage = response.ResponseData;
                submission.SubmittedAtUtc = now;
            }

            submission.UpdatedAtUtc = DateTime.UtcNow;
            db.MoadianInvoiceEvents.Add(NewEvent(
                companyId, submission, userId, "Submitted", StatusPrepared, submission.Status,
                submission.Status == StatusSubmitted
                    ? "درخواست ارسال به سامانه مؤدیان تحویل شد."
                    : "پاسخ نهایی دریافت نشد؛ پیش از هر تلاش مجدد وضعیت را استعلام کنید."));
            await db.SaveChangesAsync(ct);
        }
        catch (InvalidOperationException ex)
        {
            submission.Status = StatusFailed;
            submission.LastErrorMessage = SafeError(ex.Message);
            submission.UpdatedAtUtc = DateTime.UtcNow;
            db.MoadianInvoiceEvents.Add(NewEvent(companyId, submission, userId, "SendFailed", StatusPrepared, StatusFailed, submission.LastErrorMessage));
            await db.SaveChangesAsync(ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            // The request may have reached INTA even if the response was lost. Never auto-retry.
            submission.Status = StatusUnknown;
            submission.LastErrorMessage = "نتیجه ارسال نامشخص است؛ ممکن است بسته به سازمان رسیده باشد. ابتدا استعلام بگیرید.";
            submission.UpdatedAtUtc = DateTime.UtcNow;
            db.MoadianInvoiceEvents.Add(NewEvent(companyId, submission, userId, "SendOutcomeUnknown", StatusPrepared, StatusUnknown,
                SafeError(ex.GetBaseException().Message)));
            await db.SaveChangesAsync(CancellationToken.None);
        }
        catch (OperationCanceledException)
        {
            submission.Status = StatusUnknown;
            submission.LastErrorMessage = "عملیات متوقف شد؛ برای جلوگیری از ارسال تکراری ابتدا وضعیت صورتحساب را استعلام کنید.";
            submission.UpdatedAtUtc = DateTime.UtcNow;
            db.MoadianInvoiceEvents.Add(NewEvent(companyId, submission, userId, "SendCancelledUnknown", StatusPrepared, StatusUnknown,
                submission.LastErrorMessage));
            await db.SaveChangesAsync(CancellationToken.None);
        }

        return submission;
    }

    public async Task<MoadianInvoiceSubmission> SimulateSalesOrderAsync(
        int companyId,
        int salesOrderId,
        string userId,
        CancellationToken ct = default)
    {
        EnsureCompany(companyId);
        if (string.IsNullOrWhiteSpace(userId))
            throw new InvalidOperationException("شناسه کاربر معتبر نیست.");

        var order = await db.SalesOrders
            .Include(x => x.Customer)
            .Include(x => x.Lines)
            .SingleOrDefaultAsync(x => x.CompanyId == companyId && x.Id == salesOrderId, ct)
            ?? throw new KeyNotFoundException("سفارش فروش پیدا نشد.");

        if (order.Status is not (SalesOrderStatus.Confirmed or SalesOrderStatus.Delivered))
            throw new InvalidOperationException("فقط سفارش تأییدشده یا تحویل‌شده قابل آزمون است.");

        var existing = await db.MoadianInvoiceSubmissions
            .SingleOrDefaultAsync(x => x.CompanyId == companyId && x.SalesOrderId == salesOrderId, ct);
        if (existing is not null && !CanSimulateStatus(existing.Status))
            throw new InvalidOperationException("برای این سفارش سابقه ارسال واقعی ثبت شده است؛ آزمون داخلی مجاز نیست.");

        var profile = await db.CrmCustomerProfiles.AsNoTracking()
            .SingleOrDefaultAsync(x => x.CompanyId == companyId && x.CustomerId == order.CustomerId, ct);
        var codes = order.Lines.Select(x => x.ProductCode).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().ToArray();
        var mappings = await db.MoadianProductMappings.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.IsActive && codes.Contains(x.ProductCode))
            .ToDictionaryAsync(x => x.ProductCode, StringComparer.Ordinal, ct);

        var blockers = ValidateOrder(order, profile, mappings, requireLiveConfiguration: false);
        if (blockers.Count > 0)
            throw new InvalidOperationException(string.Join(" | ", blockers));

        var simulatedTaxId = "SIM-" + order.Id.ToString(CultureInfo.InvariantCulture) + "-" + Guid.NewGuid().ToString("N");
        var payload = BuildInvoice(order, profile!, mappings, simulatedTaxId);
        if (payload.Header is null || payload.Body.Count != order.Lines.Count)
            throw new InvalidOperationException("ساختار آزمایشی صورتحساب کامل نیست.");

        const string message = "آزمون داخلی با موفقیت انجام شد؛ اعتبارسنجی مشتری، نگاشت کالا، محاسبات و ساختار صورتحساب بررسی شد. هیچ درخواستی به سرویس سازمان امور مالیاتی ارسال نشد.";
        var now = DateTime.UtcNow;
        MoadianInvoiceSubmission submission;
        if (existing is null)
        {
            submission = new MoadianInvoiceSubmission
            {
                CompanyId = companyId,
                SalesOrderId = order.Id,
                TaxId = simulatedTaxId,
                CreatedByUserId = userId,
                CreatedAtUtc = now
            };
            db.MoadianInvoiceSubmissions.Add(submission);
        }
        else
        {
            submission = existing;
            submission.TaxId = simulatedTaxId;
        }

        var previousStatus = existing?.Status;
        submission.Status = StatusSimulation;
        submission.ExternalUid = null;
        submission.ReferenceNumber = null;
        submission.ExternalStatus = "LOCAL_SIMULATION";
        submission.Article6Status = null;
        submission.LastErrorCode = "SIMULATION_ONLY";
        submission.LastErrorMessage = message;
        submission.SubmittedAtUtc = null;
        submission.LastInquiryAtUtc = null;
        submission.UpdatedAtUtc = now;
        await db.SaveChangesAsync(ct);

        db.MoadianInvoiceEvents.Add(NewEvent(
            companyId, submission, userId, "LocalSimulation", previousStatus, StatusSimulation, message));
        await db.SaveChangesAsync(ct);
        return submission;
    }

    public async Task<MoadianInvoiceSubmission> InquireAsync(
        int companyId,
        int submissionId,
        string userId,
        CancellationToken ct = default)
    {
        EnsureCompany(companyId);
        var submission = await db.MoadianInvoiceSubmissions
            .SingleOrDefaultAsync(x => x.CompanyId == companyId && x.Id == submissionId, ct)
            ?? throw new KeyNotFoundException("سابقه ارسال پیدا نشد.");

        EnsureExternalInquiryAllowed(submission);
        if (submission.Status == StatusPrepared)
            throw new InvalidOperationException("درخواست هنوز در مرحله آماده‌سازی است؛ کمی بعد دوباره استعلام کنید.");

        var previous = submission.Status;
        var result = (await taxApi.InquiryInvoiceStatusAsync([submission.TaxId], ct))
            .FirstOrDefault(x => string.Equals(x.TaxId, submission.TaxId, StringComparison.Ordinal));

        submission.LastInquiryAtUtc = DateTime.UtcNow;
        submission.UpdatedAtUtc = DateTime.UtcNow;

        if (result is null)
        {
            db.MoadianInvoiceEvents.Add(NewEvent(companyId, submission, userId, "InquiryNoResult", previous, previous,
                "سرویس برای این شناسه مالیاتی نتیجه‌ای برنگرداند."));
        }
        else
        {
            submission.ExternalStatus = Limit(result.InvoiceStatus, 64);
            submission.Article6Status = Limit(result.Article6Status, 64);
            submission.LastErrorMessage = Limit(result.Error, 2000);

            var normalized = NormalizeExternalStatus(result.InvoiceStatus, result.Error);
            if (normalized is not null)
                submission.Status = normalized;
            if (!string.IsNullOrWhiteSpace(result.Error))
                submission.LastErrorCode = "INTA_STATUS_ERROR";
            else
                submission.LastErrorCode = null;

            db.MoadianInvoiceEvents.Add(NewEvent(
                companyId, submission, userId, "StatusInquiry", previous, submission.Status,
                $"وضعیت دریافتی: {submission.ExternalStatus ?? "نامشخص"}؛ وضعیت ماده ۶: {submission.Article6Status ?? "نامشخص"}؛ {submission.LastErrorMessage ?? ""}"));
        }

        await db.SaveChangesAsync(ct);
        return submission;
    }

    private List<string> ValidateOrder(
        SalesOrder order,
        CrmCustomerProfile? profile,
        IReadOnlyDictionary<string, MoadianProductMapping> mappings,
        bool requireLiveConfiguration = true)
    {
        var blockers = new List<string>();

        if (requireLiveConfiguration)
        {
            if (!MoadianInvoiceSubmissionService.IsIranianEconomicCode(_options.SellerEconomicCode))
                blockers.Add("شماره اقتصادی فروشنده در تنظیمات مؤدیان ثبت یا تأیید نشده است.");
            if (string.IsNullOrWhiteSpace(_options.MemoryId))
                blockers.Add("شناسه حافظه مالیاتی ثبت نشده است.");
            if (string.IsNullOrWhiteSpace(_options.CertificateThumbprint))
                blockers.Add("گواهی امضای دیجیتال پیکربندی نشده است.");
        }
        if (!string.Equals(order.CurrencyCode, "IRR", StringComparison.OrdinalIgnoreCase))
            blockers.Add("این گردش‌کار فعلاً فقط صورتحساب ریالی را پشتیبانی می‌کند؛ صورتحساب ارزی باید با الگوی صادرات/فروش ارز ساخته شود.");
        if (order.Lines.Count == 0)
            blockers.Add("سفارش فاقد ردیف کالا یا خدمت است.");
        if (profile is null)
            blockers.Add("اطلاعات مالیاتی خریدار در پرونده مشتری ثبت نشده است.");
        else
        {
            if (profile.TaxMainTypeCode is not (1 or 2 or 3 or 4 or 5))
                blockers.Add("نوع شخص خریدار باید در پرونده مشتری با کد معتبر ۱ تا ۵ ثبت شود.");

            var hasBuyerEconomicCode = MoadianInvoiceSubmissionService.IsIranianEconomicCode(profile.EconomicCode);
            var hasBuyerNationalId = Regex.IsMatch(profile.BuyerNationalId ?? string.Empty, "^[0-9]{10,12}$", RegexOptions.CultureInvariant);
            var hasPostalCode = Regex.IsMatch(profile.PostalCode ?? string.Empty, "^[0-9]{10}$", RegexOptions.CultureInvariant);

            if (profile.TaxMainTypeCode is 2 or 3 && !hasBuyerEconomicCode)
                blockers.Add("شماره اقتصادی ۱۱ یا ۱۴ رقمی خریدار حقوقی/مشارکت مدنی ثبت نشده است.");
            if (profile.TaxMainTypeCode is 1 or 4 && !hasBuyerEconomicCode && !(hasBuyerNationalId && hasPostalCode))
                blockers.Add("برای خریدار حقیقی/اتباع، شماره اقتصادی معتبر یا شماره ملی/فراگیر به‌همراه کد پستی ۱۰ رقمی لازم است.");
        }

        decimal subtotal = 0m, discount = 0m, tax = 0m, total = 0m;
        foreach (var line in order.Lines)
        {
            if (string.IsNullOrWhiteSpace(line.ProductCode) || !mappings.TryGetValue(line.ProductCode, out var mapping))
            {
                blockers.Add($"نگاشت شناسه مالیاتی برای کالای «{line.ProductNameSnapshot}» با کد {line.ProductCode} ثبت نشده است.");
                continue;
            }

            if (!Regex.IsMatch(mapping.StandardProductServiceId, "^[0-9]{13}$", RegexOptions.CultureInvariant))
                blockers.Add($"شناسه استاندارد ۱۳ رقمی برای کالای «{line.ProductNameSnapshot}» معتبر نیست.");
            if (!Regex.IsMatch(mapping.MeasurementUnitCode, "^[0-9]{3,8}$", RegexOptions.CultureInvariant))
                blockers.Add($"کد واحد اندازه‌گیری کالای «{line.ProductNameSnapshot}» معتبر نیست.");

            if (line.Quantity <= 0 || line.UnitPrice < 0 || line.DiscountAmount < 0 || line.TaxAmount < 0)
            {
                blockers.Add($"مقادیر مقداری/مالی کالای «{line.ProductNameSnapshot}» معتبر نیست.");
                continue;
            }

            var lineGross = decimal.Round(line.Quantity * line.UnitPrice, 0, MidpointRounding.AwayFromZero);
            var lineNet = lineGross - line.DiscountAmount;
            var expectedTax = decimal.Round(lineNet * mapping.VatRatePercent / 100m, 0, MidpointRounding.AwayFromZero);
            var expectedTotal = lineNet + line.TaxAmount;

            if (lineGross != line.Quantity * line.UnitPrice)
                blockers.Add($"مبلغ ردیف «{line.ProductNameSnapshot}» اعشار دارد؛ مبلغ صورتحساب باید مطابق واحد ریال باشد.");
            if (lineNet < 0 || line.LineTotal != expectedTotal)
                blockers.Add($"جمع ردیف «{line.ProductNameSnapshot}» با تخفیف و مالیات همخوانی ندارد.");
            if (line.TaxAmount != expectedTax)
                blockers.Add($"مالیات ردیف «{line.ProductNameSnapshot}» با نرخ نگاشت‌شده {mapping.VatRatePercent}% مطابقت ندارد.");

            subtotal += lineGross;
            discount += line.DiscountAmount;
            tax += line.TaxAmount;
            total += line.LineTotal;
        }

        if (order.Subtotal != subtotal || order.DiscountTotal != discount ||
            order.TaxTotal != tax || order.GrandTotal != total ||
            order.GrandTotal != order.Subtotal - order.DiscountTotal + order.TaxTotal)
            blockers.Add("جمع مبالغ سربرگ سفارش با مجموع ردیف‌ها همخوانی ندارد.");

        return blockers.Distinct(StringComparer.Ordinal).ToList();
    }

    private InvoiceDto BuildInvoice(
        SalesOrder order,
        CrmCustomerProfile profile,
        IReadOnlyDictionary<string, MoadianProductMapping> mappings,
        string taxId)
    {
        var tob = profile.TaxMainTypeCode!.Value;
        var header = new HeaderDto
        {
            taxid = taxId,
            indatim = new DateTimeOffset(DateTime.SpecifyKind(order.OrderDateUtc, DateTimeKind.Utc)).ToUnixTimeMilliseconds(),
            indati2m = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            inty = _options.InvoiceType,
            inno = order.OrderNumber,
            inp = _options.InvoicePattern,
            ins = 1,
            tins = _options.SellerEconomicCode,
            tob = tob,
            tinb = MoadianInvoiceSubmissionService.IsIranianEconomicCode(profile.EconomicCode) ? profile.EconomicCode : null,
            bid = Regex.IsMatch(profile.BuyerNationalId ?? string.Empty, "^[0-9]{10,12}$", RegexOptions.CultureInvariant)
                ? profile.BuyerNationalId
                : null,
            bpc = Regex.IsMatch(profile.PostalCode ?? string.Empty, "^[0-9]{10}$", RegexOptions.CultureInvariant)
                ? profile.PostalCode
                : null,
            tprdis = ToRials(order.Subtotal),
            tdis = ToRials(order.DiscountTotal),
            tadis = ToRials(order.Subtotal - order.DiscountTotal),
            tvam = ToRials(order.TaxTotal),
            todam = 0,
            tbill = ToRials(order.GrandTotal)
        };

        var body = order.Lines.OrderBy(x => x.LineNumber).Select(line =>
        {
            var mapping = mappings[line.ProductCode];
            var gross = decimal.Round(line.Quantity * line.UnitPrice, 0, MidpointRounding.AwayFromZero);
            return new BodyItemDto
            {
                sstid = mapping.StandardProductServiceId,
                sstt = line.ProductNameSnapshot,
                mu = mapping.MeasurementUnitCode,
                am = line.Quantity,
                fee = line.UnitPrice,
                prdis = ToRials(gross),
                dis = ToRials(line.DiscountAmount),
                adis = ToRials(gross - line.DiscountAmount),
                vra = mapping.VatRatePercent,
                vam = ToRials(line.TaxAmount),
                tsstam = ToRials(line.LineTotal)
            };
        }).ToList();

        return new InvoiceDto { Header = header, Body = body, Payments = [] };
    }

    private static long ToRials(decimal value)
    {
        var rounded = decimal.Round(value, 0, MidpointRounding.AwayFromZero);
        return checked((long)rounded);
    }

    private static MoadianInvoiceEvent NewEvent(
        int companyId,
        MoadianInvoiceSubmission submission,
        string userId,
        string eventType,
        string? previousStatus,
        string newStatus,
        string? message) => new()
    {
        CompanyId = companyId,
        Submission = submission,
        SubmissionId = submission.Id,
        EventType = eventType,
        PreviousStatus = previousStatus,
        NewStatus = newStatus,
        ExternalUid = submission.ExternalUid,
        ReferenceNumber = submission.ReferenceNumber,
        ErrorCode = submission.LastErrorCode,
        Message = Limit(message, 2000),
        CreatedByUserId = userId,
        OccurredAtUtc = DateTime.UtcNow
    };

    private static string? NormalizeExternalStatus(string? status, string? error)
    {
        if (!string.IsNullOrWhiteSpace(error)) return StatusRejected;
        var value = (status ?? string.Empty).Trim().ToUpperInvariant();
        return value switch
        {
            "SUCCESS" or "ACCEPTED" or "ACCEPT" => StatusAccepted,
            "FAILED" or "REJECTED" or "REJECT" => StatusRejected,
            "PENDING" or "IN_PROGRESS" or "PROCESSING" => StatusProcessing,
            _ => null
        };
    }

    private static string SafeError(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "خطای نامشخص در ارتباط با سامانه مؤدیان.";
        var text = value.Trim();
        if (text.Length > 500) text = text[..500];
        return text;
    }

    private static string? Limit(string? value, int maximum) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Length <= maximum ? value : value[..maximum];

    private static void EnsureCompany(int companyId)
    {
        if (companyId <= 0)
            throw new InvalidOperationException("شرکت فعال معتبر برای عملیات مؤدیان انتخاب نشده است.");
    }
}
