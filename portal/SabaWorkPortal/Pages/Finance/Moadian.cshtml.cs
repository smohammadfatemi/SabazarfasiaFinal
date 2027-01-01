using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SabaWorkPortal.Data;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Finance;

[Authorize]
public sealed class MoadianModel(
    PortalDbContext db,
    IMoadianConnectionService moadian,
    IMoadianInvoiceWorkflowService workflow,
    IOptions<MoadianOptions> options,
    MenuPermissionService menuPermissions) : PageModel
{
    private readonly MoadianOptions _options = options.Value;
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    public MoadianConnectionResult? Result { get; private set; }
    public string? ErrorMessage { get; private set; }
    public string? WorkflowNotice { get; private set; }
    public string? WorkflowError { get; private set; }
    public bool HasMemoryId => !string.IsNullOrWhiteSpace(_options.MemoryId);
    public bool HasCertificateThumbprint => !string.IsNullOrWhiteSpace(_options.CertificateThumbprint);
    public bool HasSellerEconomicCode => MoadianInvoiceSubmissionService.IsIranianEconomicCode(_options.SellerEconomicCode);
    public IReadOnlyList<MoadianQueueItem> Queue { get; private set; } = [];
    public IReadOnlyList<MoadianHistoryItem> History { get; private set; } = [];
    public IReadOnlyList<MoadianProductMappingItem> ProductMappings { get; private set; } = [];
    public IReadOnlyList<MoadianUnmappedProduct> UnmappedProducts { get; private set; } = [];

    [BindProperty] public string MappingProductCode { get; set; } = "";
    [BindProperty] public string StandardProductServiceId { get; set; } = "";
    [BindProperty] public string MeasurementUnitCode { get; set; } = "";
    [BindProperty] public decimal VatRatePercent { get; set; }

    private async Task<bool> CanAccessAsync(CancellationToken ct) =>
        await menuPermissions.CanAccessAsync(User, "Finance", ct);

    private async Task<bool> CanManageAsync(CancellationToken ct)
    {
        if (User.IsInRole("SuperAdmin")) return true;
        var role = await menuPermissions.GetCurrentRoleAsync(User, ct);
        return role is "CompanyAdmin" or "FinanceManager";
    }

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (!await CanAccessAsync(ct)) return Forbid();
        WorkflowNotice = TempData["MoadianNotice"] as string;
        WorkflowError = TempData["MoadianError"] as string;
        await LoadWorkflowAsync(ct);
        return Page();
    }

    public async Task<IActionResult> OnPostTestConnectionAsync(CancellationToken ct)
    {
        if (!await CanAccessAsync(ct) || !await CanManageAsync(ct)) return Forbid();
        try
        {
            Result = await moadian.TestConnectionAsync(ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException)
        {
            ErrorMessage = ex.GetBaseException().Message;
        }
        await LoadWorkflowAsync(ct);
        return Page();
    }

    public async Task<IActionResult> OnPostTestAuthenticatedConnectionAsync(CancellationToken ct)
    {
        if (!await CanAccessAsync(ct) || !await CanManageAsync(ct)) return Forbid();
        try
        {
            Result = await moadian.TestAuthenticatedConnectionAsync(ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or CryptographicException or TaskCanceledException or InvalidOperationException)
        {
            ErrorMessage = ex.GetBaseException().Message;
        }
        await LoadWorkflowAsync(ct);
        return Page();
    }

    public async Task<IActionResult> OnPostSaveProductMappingAsync(CancellationToken ct)
    {
        if (!await CanAccessAsync(ct) || !await CanManageAsync(ct)) return Forbid();
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();
        try
        {
            await workflow.UpsertProductMappingAsync(
                companyId, UserId, MappingProductCode, StandardProductServiceId, MeasurementUnitCode, VatRatePercent, ct);
            TempData["MoadianNotice"] = "نگاشت کالا/خدمت ذخیره شد.";
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            TempData["MoadianError"] = ex.GetBaseException().Message;
        }
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostSendInvoiceAsync(int salesOrderId, CancellationToken ct)
    {
        if (!await CanAccessAsync(ct) || !await CanManageAsync(ct)) return Forbid();
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();
        try
        {
            var submission = await workflow.SendSalesOrderAsync(companyId, salesOrderId, UserId, ct);
            TempData["MoadianNotice"] = submission.Status switch
            {
                "Submitted" => $"ارسال سفارش ثبت شد. شناسه مالیاتی: {submission.TaxId}",
                "Unknown" => "نتیجه ارسال قطعی نیست؛ قبل از هر ارسال مجدد، وضعیت را استعلام کنید.",
                _ => $"وضعیت ثبت صورتحساب: {submission.Status}"
            };
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or KeyNotFoundException or DbUpdateException)
        {
            TempData["MoadianError"] = ex.GetBaseException().Message;
        }
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostSimulateInvoiceAsync(int salesOrderId, CancellationToken ct)
    {
        if (!await CanAccessAsync(ct) || !await CanManageAsync(ct)) return Forbid();
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();
        try
        {
            var submission = await workflow.SimulateSalesOrderAsync(companyId, salesOrderId, UserId, ct);
            TempData["MoadianNotice"] = "آزمون داخلی موفق بود. شناسه آزمایشی: " + submission.TaxId +
                "؛ هیچ درخواستی به سامانه مؤدیان ارسال نشد.";
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or KeyNotFoundException or DbUpdateException)
        {
            TempData["MoadianError"] = ex.GetBaseException().Message;
        }
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostInquiryAsync(int submissionId, CancellationToken ct)
    {
        if (!await CanAccessAsync(ct) || !await CanManageAsync(ct)) return Forbid();
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();
        try
        {
            var submission = await workflow.InquireAsync(companyId, submissionId, UserId, ct);
            TempData["MoadianNotice"] = $"استعلام انجام شد. وضعیت داخلی: {submission.Status}؛ وضعیت سامانه: {submission.ExternalStatus ?? "نامشخص"}";
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or KeyNotFoundException or DbUpdateException)
        {
            TempData["MoadianError"] = ex.GetBaseException().Message;
        }
        return RedirectToPage();
    }

    private async Task LoadWorkflowAsync(CancellationToken ct)
    {
        if (db.CurrentCompanyId is not int companyId || companyId <= 0)
        {
            WorkflowError ??= "شرکت فعال معتبری انتخاب نشده است.";
            return;
        }

        Queue = await workflow.GetQueueAsync(companyId, ct);
        History = await workflow.GetHistoryAsync(companyId, ct);
        ProductMappings = await workflow.GetProductMappingsAsync(companyId, ct);
        UnmappedProducts = await workflow.GetUnmappedProductsAsync(companyId, ct);
    }
}
