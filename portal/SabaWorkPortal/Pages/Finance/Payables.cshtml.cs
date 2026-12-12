using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Finance;

[Authorize]
public sealed class PayablesModel(PortalDbContext db) : PageModel
{
    public sealed record InvoiceRow(int Id, string Number, string Supplier, DateTime InvoiceDate, DateTime? DueDate, decimal Total, decimal Paid, decimal Balance, decimal Reserved, decimal Available, string Currency);
    public sealed record PaymentRow(int Id, string Number, string Supplier, DateTime PaymentDate, decimal Amount, string Currency, string Method, SupplierPaymentStatus Status, string Creator, string? Approver, string? Poster, string? BankReference);
    public IReadOnlyList<InvoiceRow> Invoices { get; private set; } = [];
    public IReadOnlyList<PaymentRow> Payments { get; private set; } = [];
    public IReadOnlyList<SupplierPayableAgingRow> AgingRows { get; private set; } = [];
    public string? Notice { get; private set; }
    public IReadOnlyDictionary<string, decimal> OutstandingByCurrency => Invoices.GroupBy(x => x.Currency).ToDictionary(g => g.Key, g => g.Sum(x => x.Balance), StringComparer.OrdinalIgnoreCase);
    [BindProperty] public int InvoiceId { get; set; }
    [BindProperty] public decimal Amount { get; set; }
    [BindProperty] public DateTime PaymentDate { get; set; } = DateTime.Today;
    [BindProperty] public string PaymentMethod { get; set; } = "BankTransfer";
    [BindProperty] public string? BankReference { get; set; }
    [BindProperty] public int PaymentRecordId { get; set; }
    [BindProperty] public string? ReviewComment { get; set; }
    [BindProperty] public string? RejectionReason { get; set; }
    [BindProperty] public string? ExternalTransactionReference { get; set; }
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
    private int CompanyId => db.CurrentCompanyId ?? 0;
    private async Task<string?> RoleAsync() => CompanyId <= 0 || UserId.Length == 0 ? null :
        await db.CompanyMemberships.AsNoTracking().Where(x => x.CompanyId == CompanyId && x.UserId == UserId && x.IsActive).Select(x => x.Role).FirstOrDefaultAsync();
    private bool CanManage(string? role) => User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "FinanceManager";

    public async Task<IActionResult> OnGetAsync()
    {
        if (!CanManage(await RoleAsync())) return Forbid();
        Notice = TempData["PayablesNotice"] as string;
        await LoadAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostCreateAsync()
    {
        if (!CanManage(await RoleAsync())) return Forbid();
        if (PaymentDate == default || Amount <= 0m || Amount != decimal.Round(Amount, 2) ||
            !new[] { "BankTransfer", "Cash", "Cheque", "Other" }.Contains(PaymentMethod, StringComparer.Ordinal))
            return await InvalidAsync("تاریخ، مبلغ با حداکثر دو رقم اعشار و روش پرداخت را بررسی کنید.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var invoice = await db.SupplierInvoices.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == InvoiceId && x.Status == SupplierInvoiceStatus.Approved);
        if (invoice is null) return await InvalidAsync("فقط فاکتور تأییدشده می‌تواند وارد گردش پرداخت شود.");
        if (PaymentDate.Date < invoice.InvoiceDateUtc.Date) return await InvalidAsync("Payment date cannot be earlier than the approved supplier invoice date.");
        var reserved = await ReservedAmountAsync(invoice.Id, null);
        var balance = invoice.TotalAmount - reserved;
        if (!SupplierPaymentRules.CanAllocate(Amount, invoice.TotalAmount, reserved)) return await InvalidAsync($"مبلغ از مانده قابل تخصیص بیشتر است. مانده قابل تخصیص: {balance:N2} {invoice.CurrencyCode}.");
        var now = DateTime.UtcNow;
        var payment = new SupplierPayment
        {
            PaymentNumber = $"PAY-{Guid.NewGuid():N}",
            SupplierId = invoice.SupplierId,
            PaymentDateUtc = DateTime.SpecifyKind(PaymentDate.Date, DateTimeKind.Utc),
            CurrencyCode = invoice.CurrencyCode,
            PaymentMethod = PaymentMethod,
            BankReference = string.IsNullOrWhiteSpace(BankReference) ? null : BankReference.Trim()[..Math.Min(BankReference.Trim().Length, 120)],
            Amount = Amount,
            Status = SupplierPaymentStatus.Submitted,
            CreatedByUserId = UserId,
            CreatedAtUtc = now,
            SubmittedAtUtc = now
        };
        payment.Allocations.Add(new SupplierPaymentAllocation { CompanyId = CompanyId, SupplierInvoiceId = invoice.Id, Amount = Amount });
        db.SupplierPayments.Add(payment);
        db.ActivityLogs.Add(new PortalActivityLog
        {
            UserId = UserId,
            ActionKey = "finance.payable.payment.submitted",
            Description = $"Payment {payment.PaymentNumber} submitted for invoice {invoice.SupplierInvoiceNumber}; amount {Amount} {invoice.CurrencyCode}.",
            EntityType = nameof(SupplierPayment),
            EntityId = payment.PaymentNumber,
            OccurredAt = now
        });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        TempData["PayablesNotice"] = $"درخواست پرداخت {payment.PaymentNumber} برای بررسی ثبت شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostApproveAsync()
    {
        if (!CanManage(await RoleAsync())) return Forbid();
        var payment = await db.SupplierPayments.Include(x => x.Allocations).SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == PaymentRecordId);
        if (payment is null) return NotFound();
        if (payment.Status != SupplierPaymentStatus.Submitted || payment.CreatedByUserId == UserId)
            return await InvalidAsync("تأیید باید توسط کاربر مجاز و مستقل از ثبت‌کننده انجام شود.");
        if (!await HasSufficientReservedBalanceAsync(payment))
            return await InvalidAsync("مانده فاکتور برای این پرداخت کافی نیست؛ درخواست را رد و مبلغ صحیح را مجدداً ثبت کنید.");
        var now = DateTime.UtcNow;
        payment.Status = SupplierPaymentStatus.Approved; payment.ApprovedByUserId = UserId; payment.ApprovedAtUtc = now;
        payment.ApprovalComment = string.IsNullOrWhiteSpace(ReviewComment) ? null : ReviewComment.Trim()[..Math.Min(ReviewComment.Trim().Length, 1000)];
        db.ActivityLogs.Add(new PortalActivityLog
        {
            UserId = UserId,
            ActionKey = "finance.payable.payment.approved",
            Description = $"Payment {payment.PaymentNumber} approved for execution.",
            EntityType = nameof(SupplierPayment),
            EntityId = payment.PaymentNumber,
            OccurredAt = now
        });
        await db.SaveChangesAsync();
        TempData["PayablesNotice"] = $"پرداخت {payment.PaymentNumber} تأیید شد و آماده ثبت اجرای پرداخت است.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostPostAsync()
    {
        if (!CanManage(await RoleAsync())) return Forbid();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var payment = await db.SupplierPayments.Include(x => x.Allocations).SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == PaymentRecordId);
        if (payment is null) return NotFound();
        if (payment.Status != SupplierPaymentStatus.Approved || payment.CreatedByUserId == UserId || payment.ApprovedByUserId == UserId)
            return await InvalidAsync("ثبت اجرای پرداخت فقط پس از تأیید و توسط کاربری غیر از ثبت‌کننده و تأییدکننده مجاز است.");
        if (!await HasSufficientReservedBalanceAsync(payment))
            return await InvalidAsync("مانده قابل پرداخت تغییر کرده است؛ اجرای این پرداخت مجاز نیست.");
        var externalReference = (ExternalTransactionReference ?? "").Trim();
        if (externalReference.Length is < 3 or > 120) return await InvalidAsync("A valid payment document, receipt or transaction reference is required.");
        var now = DateTime.UtcNow;
        if (payment.PaymentDateUtc.Date > now.Date) return await InvalidAsync("A scheduled payment cannot be posted before its payment date.");
        payment.Status = SupplierPaymentStatus.Posted; payment.PostedByUserId = UserId; payment.PostedAtUtc = now;
        payment.ExternalTransactionReference = externalReference;
        db.ActivityLogs.Add(new PortalActivityLog
        {
            UserId = UserId,
            ActionKey = "finance.payable.payment.posted",
            Description = $"Payment {payment.PaymentNumber} posted; amount {payment.Amount} {payment.CurrencyCode}; external reference {payment.ExternalTransactionReference ?? "not supplied"}.",
            EntityType = nameof(SupplierPayment),
            EntityId = payment.PaymentNumber,
            OccurredAt = now
        });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        TempData["PayablesNotice"] = $"اجرای پرداخت {payment.PaymentNumber} ثبت شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRejectAsync()
    {
        if (!CanManage(await RoleAsync())) return Forbid();
        var reason = (RejectionReason ?? "").Trim();
        if (reason.Length is < 10 or > 1000) return await InvalidAsync("علت رد باید بین ۱۰ تا ۱۰۰۰ نویسه باشد.");
        var payment = await db.SupplierPayments.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == PaymentRecordId);
        if (payment is null) return NotFound();
        if (payment.Status != SupplierPaymentStatus.Submitted || payment.CreatedByUserId == UserId)
            return await InvalidAsync("فقط درخواست در انتظار بررسی، توسط بازبین مستقل قابل رد است.");
        var now = DateTime.UtcNow;
        payment.Status = SupplierPaymentStatus.Rejected; payment.RejectedByUserId = UserId; payment.RejectedAtUtc = now; payment.RejectionReason = reason;
        db.ActivityLogs.Add(new PortalActivityLog
        {
            UserId = UserId,
            ActionKey = "finance.payable.payment.rejected",
            Description = $"Payment {payment.PaymentNumber} rejected; reason: {reason}.",
            EntityType = nameof(SupplierPayment),
            EntityId = payment.PaymentNumber,
            OccurredAt = now
        });
        await db.SaveChangesAsync();
        TempData["PayablesNotice"] = $"درخواست پرداخت {payment.PaymentNumber} رد شد و مانده فاکتور آزاد شد.";
        return RedirectToPage();
    }

    private async Task<decimal> ReservedAmountAsync(int invoiceId, int? exceptPaymentId)
        => await db.SupplierPaymentAllocations.Where(a => a.CompanyId == CompanyId && a.SupplierInvoiceId == invoiceId &&
            db.SupplierPayments.Any(p => p.CompanyId == CompanyId && p.Id == a.SupplierPaymentId &&
                p.Status != SupplierPaymentStatus.Rejected &&
                (!exceptPaymentId.HasValue || p.Id != exceptPaymentId.Value)))
            .Select(a => (decimal?)a.Amount).SumAsync() ?? 0m;

    private async Task<bool> HasSufficientReservedBalanceAsync(SupplierPayment payment)
    {
        if (payment.Allocations.Count != 1) return false;
        var allocation = payment.Allocations.Single();
        var invoice = await db.SupplierInvoices.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == allocation.SupplierInvoiceId &&
            x.Status == SupplierInvoiceStatus.Approved && x.SupplierId == payment.SupplierId && x.CurrencyCode == payment.CurrencyCode);
        if (invoice is null || allocation.Amount != payment.Amount) return false;
        var otherReserved = await ReservedAmountAsync(invoice.Id, payment.Id);
        return SupplierPaymentRules.CanAllocate(allocation.Amount, invoice.TotalAmount, otherReserved);
    }

    private async Task<IActionResult> InvalidAsync(string message)
    {
        ModelState.AddModelError(string.Empty, message); await LoadAsync(); return Page();
    }

    private async Task LoadAsync()
    {
        var invoices = await db.SupplierInvoices.AsNoTracking().Where(x => x.CompanyId == CompanyId && x.Status == SupplierInvoiceStatus.Approved)
            .Join(db.ProcurementSuppliers.AsNoTracking(), x => new { x.CompanyId, x.SupplierId }, s => new { s.CompanyId, SupplierId = s.Id },
                (x, s) => new { Invoice = x, Supplier = s.LegalName })
            .OrderBy(x => x.Invoice.DueDateUtc ?? x.Invoice.InvoiceDateUtc).ToListAsync();
        var ids = invoices.Select(x => x.Invoice.Id).ToArray();
        var paid = ids.Length == 0 ? new Dictionary<int, decimal>() :
            await (from a in db.SupplierPaymentAllocations.AsNoTracking()
                   join p in db.SupplierPayments.AsNoTracking() on new { a.CompanyId, PaymentId = a.SupplierPaymentId } equals new { p.CompanyId, PaymentId = p.Id }
                   where a.CompanyId == CompanyId && ids.Contains(a.SupplierInvoiceId) && p.Status == SupplierPaymentStatus.Posted
                   group a by a.SupplierInvoiceId into g
                   select new { InvoiceId = g.Key, Amount = g.Sum(x => x.Amount) })
                .ToDictionaryAsync(x => x.InvoiceId, x => x.Amount);
        var reserved = ids.Length == 0 ? new Dictionary<int, decimal>() :
            await (from a in db.SupplierPaymentAllocations.AsNoTracking()
                   join p in db.SupplierPayments.AsNoTracking() on new { a.CompanyId, PaymentId = a.SupplierPaymentId } equals new { p.CompanyId, PaymentId = p.Id }
                   where a.CompanyId == CompanyId && ids.Contains(a.SupplierInvoiceId) &&
                         p.Status != SupplierPaymentStatus.Rejected
                   group a by a.SupplierInvoiceId into g
                   select new { InvoiceId = g.Key, Amount = g.Sum(x => x.Amount) })
                .ToDictionaryAsync(x => x.InvoiceId, x => x.Amount);
        Invoices = invoices.Select(x =>
        {
            var paidAmount = paid.GetValueOrDefault(x.Invoice.Id);
            var reservedAmount = reserved.GetValueOrDefault(x.Invoice.Id);
            return new InvoiceRow(x.Invoice.Id, x.Invoice.SupplierInvoiceNumber, x.Supplier, x.Invoice.InvoiceDateUtc, x.Invoice.DueDateUtc,
                x.Invoice.TotalAmount, paidAmount, Math.Max(0m, x.Invoice.TotalAmount - paidAmount), reservedAmount,
                Math.Max(0m, x.Invoice.TotalAmount - reservedAmount), x.Invoice.CurrencyCode);
        }).ToArray();
        AgingRows = SupplierPayablesAgingCalculator.Calculate(
            Invoices.Select(x => new SupplierPayableAgingInput(x.Currency, x.DueDate, x.Balance)), DateTime.UtcNow.Date);
        Payments = await (from p in db.SupplierPayments.AsNoTracking()
                          join s in db.ProcurementSuppliers.AsNoTracking() on new { p.CompanyId, p.SupplierId } equals new { s.CompanyId, SupplierId = s.Id }
                          where p.CompanyId == CompanyId
                          orderby p.CreatedAtUtc descending
                          select new PaymentRow(p.Id, p.PaymentNumber, s.LegalName, p.PaymentDateUtc, p.Amount, p.CurrencyCode, p.PaymentMethod,
                              p.Status, p.CreatedByUserId, p.ApprovedByUserId, p.PostedByUserId, p.BankReference))
            .Take(200).ToListAsync();
    }
}
