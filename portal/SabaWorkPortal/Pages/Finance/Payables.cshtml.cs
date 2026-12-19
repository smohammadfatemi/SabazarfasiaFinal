using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Finance;

[Authorize]
public sealed class PayablesModel(PortalDbContext db, FinanceJournalPostingService journalPosting) : PageModel
{
    public sealed record InvoiceRow(int Id, string Number, string Supplier, DateTime InvoiceDate, DateTime? DueDate, decimal Total, decimal Paid, decimal Balance, decimal Reserved, decimal Available, string Currency);
    public sealed record PaymentRow(int Id, string Number, string Supplier, DateTime PaymentDate, decimal Amount, string Currency, string Method, SupplierPaymentStatus Status, string Creator, string? Approver, string? Poster, string? BankReference);
    public IReadOnlyList<InvoiceRow> Invoices { get; private set; } = [];
    public IReadOnlyList<PaymentRow> Payments { get; private set; } = [];
    public IReadOnlyList<SupplierPayableAgingRow> AgingRows { get; private set; } = [];
    public IReadOnlyList<SelectListItem> BankAccountOptions { get; private set; } = [];
    public string? Notice { get; private set; }
    public IReadOnlyDictionary<string, decimal> OutstandingByCurrency => Invoices.GroupBy(x => x.Currency).ToDictionary(g => g.Key, g => g.Sum(x => x.Balance), StringComparer.OrdinalIgnoreCase);
    [BindProperty] public int InvoiceId { get; set; }
    [BindProperty] public int BankAccountId { get; set; }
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
        if (!invoice.FinanceJournalId.HasValue)
            return await InvalidAsync("این فاکتور هنوز سند دفتر کل ندارد؛ تا زمان ثبت حسابداری فاکتور، پرداخت آن مجاز نیست.");
        if (PaymentDate.Date < invoice.InvoiceDateUtc.Date) return await InvalidAsync("Payment date cannot be earlier than the approved supplier invoice date.");
        var bankAccount = await db.FinanceBankAccounts.SingleOrDefaultAsync(x =>
            x.CompanyId == CompanyId && x.Id == BankAccountId && x.IsActive
            && x.CurrencyCode == invoice.CurrencyCode);
        if (bankAccount is null)
            return await InvalidAsync("برای ارز فاکتور، یک حساب بانکی/صندوق فعال و معتبر انتخاب کنید.");

        var reserved = await ReservedAmountAsync(invoice.Id, null);
        var balance = invoice.TotalAmount - reserved;
        if (!SupplierPaymentRules.CanAllocate(Amount, invoice.TotalAmount, reserved)) return await InvalidAsync($"مبلغ از مانده قابل تخصیص بیشتر است. مانده قابل تخصیص: {balance:N2} {invoice.CurrencyCode}.");
        var now = DateTime.UtcNow;
        var payment = new SupplierPayment
        {
            PaymentNumber = $"PAY-{Guid.NewGuid():N}",
            SupplierId = invoice.SupplierId,
            BankAccountId = bankAccount.Id,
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
        if (payment.Status != SupplierPaymentStatus.Submitted || !SabaWorkPortal.Services.FinanceApprovalPolicy.IsIndependentApprover(payment.CreatedByUserId, UserId))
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
        var payment = await db.SupplierPayments.Include(x => x.Allocations)
            .SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == PaymentRecordId);
        if (payment is null) return NotFound();
        if (payment.Status != SupplierPaymentStatus.Approved || payment.CreatedByUserId == UserId || payment.ApprovedByUserId == UserId)
            return await InvalidAsync("ثبت اجرای پرداخت فقط پس از تأیید و توسط کاربری غیر از ثبت‌کننده و تأییدکننده مجاز است.");
        if (!await HasSufficientReservedBalanceAsync(payment))
            return await InvalidAsync("مانده قابل پرداخت تغییر کرده است؛ اجرای این پرداخت مجاز نیست.");
        if (payment.FinanceJournalId.HasValue)
            return await InvalidAsync("برای این پرداخت قبلاً سند دفتر کل ایجاد شده است؛ وضعیت سند را بررسی کنید.");

        var externalReference = (ExternalTransactionReference ?? "").Trim();
        if (externalReference.Length is < 3 or > 120)
            return await InvalidAsync("شماره سند بانکی، رسید یا شناسه تراکنش معتبر الزامی است.");
        var now = DateTime.UtcNow;
        if (payment.PaymentDateUtc.Date > now.Date)
            return await InvalidAsync("پرداخت زمان‌بندی‌شده پیش از تاریخ سررسید قابل ثبت قطعی نیست.");

        var allocation = payment.Allocations.Single();
        var invoice = await db.SupplierInvoices.SingleOrDefaultAsync(x =>
            x.CompanyId == CompanyId && x.Id == allocation.SupplierInvoiceId
            && x.Status == SupplierInvoiceStatus.Approved);
        if (invoice is null)
            return await InvalidAsync("فاکتور تأییدشده مرتبط با این پرداخت پیدا نشد.");
        var supplier = await db.ProcurementSuppliers.SingleOrDefaultAsync(x =>
            x.CompanyId == CompanyId && x.Id == payment.SupplierId && x.IsActive);
        if (supplier is null)
            return await InvalidAsync("تأمین‌کننده معتبر برای این پرداخت پیدا نشد.");

        var bankAccount = payment.BankAccountId.HasValue
            ? await db.FinanceBankAccounts.SingleOrDefaultAsync(x =>
                x.CompanyId == CompanyId && x.Id == payment.BankAccountId.Value && x.IsActive
                && x.CurrencyCode == payment.CurrencyCode)
            : null;
        if (bankAccount is null)
            return await InvalidAsync("حساب بانکی/صندوق فعال و هم‌ارز با ارز پرداخت روی درخواست ثبت نشده است.");

        var journalDate = DateOnly.FromDateTime(payment.PaymentDateUtc);
        var period = await db.FinanceFiscalPeriods.SingleOrDefaultAsync(x =>
            x.CompanyId == CompanyId && x.Status == FinancePeriodStatus.Open
            && x.StartDate <= journalDate && x.EndDate >= journalDate);
        if (period is null)
            return await InvalidAsync("برای تاریخ پرداخت، دوره مالی باز و معتبر وجود ندارد.");

        var payableAccountIds = await db.FinanceAccountAnalysisMappings.AsNoTracking()
            .Where(x => x.CompanyId == CompanyId && x.Role == FinanceAnalysisRole.PayablesControl
                && x.EffectiveFrom <= journalDate && (!x.EffectiveTo.HasValue || x.EffectiveTo.Value >= journalDate))
            .Select(x => x.AccountId).Distinct().ToListAsync();
        if (payableAccountIds.Count != 1)
            return await InvalidAsync("برای نقش «حساب‌های پرداختنی» باید دقیقاً یک حساب کنترل فعال و تاریخ‌معتبر در نگاشت مالی شرکت تعریف شده باشد.");

        var payableAccount = await db.FinanceAccounts.SingleOrDefaultAsync(x =>
            x.CompanyId == CompanyId && x.Id == payableAccountIds[0] && x.IsActive && x.IsPosting);
        var bankGlAccount = await db.FinanceAccounts.SingleOrDefaultAsync(x =>
            x.CompanyId == CompanyId && x.Id == bankAccount.GeneralLedgerAccountId && x.IsActive && x.IsPosting);
        if (payableAccount is null || bankGlAccount is null || payableAccount.Id == bankGlAccount.Id)
            return await InvalidAsync("حساب پرداختنی یا حساب دفتر کل بانک/صندوق معتبر و ثبت‌پذیر نیست.");

        var exchangeRate = 1m;
        if (!string.Equals(payment.CurrencyCode, "IRR", StringComparison.OrdinalIgnoreCase))
        {
            var approvedRate = await db.FinanceExchangeRates.AsNoTracking()
                .Where(x => x.CompanyId == CompanyId && x.CurrencyCode == payment.CurrencyCode
                    && x.IsApproved && x.EffectiveDate <= journalDate)
                .OrderByDescending(x => x.EffectiveDate)
                .FirstOrDefaultAsync();
            if (approvedRate is null || approvedRate.RateToBase <= 0m)
                return await InvalidAsync("برای ارز پرداخت، نرخ تبدیل تأییدشده تا تاریخ سند مالی وجود ندارد.");
            exchangeRate = approvedRate.RateToBase;
        }

        var baseAmount = decimal.Round(payment.Amount * exchangeRate, 4, MidpointRounding.AwayFromZero);
        if (baseAmount <= 0m)
            return await InvalidAsync("مبلغ تبدیل‌شده پرداخت به ارز پایه معتبر نیست.");

        var sourceDocumentId = payment.Id.ToString();
        if (await db.FinanceJournals.AnyAsync(x => x.CompanyId == CompanyId
            && x.SourceModule == "Procurement" && x.SourceDocumentType == nameof(SupplierPayment)
            && x.SourceDocumentId == sourceDocumentId))
            return await InvalidAsync("سند دفتر کل با مرجع این پرداخت قبلاً ثبت شده است؛ برای جلوگیری از ثبت تکراری، ابتدا مغایرت را بررسی کنید.");

        var journal = new FinanceJournal
        {
            CompanyId = CompanyId,
            Number = $"AP-PAY-{payment.Id:D10}",
            JournalDate = journalDate,
            FiscalPeriodId = period.Id,
            Status = FinanceJournalStatus.Approved,
            Description = $"تسویه فاکتور تأمین‌کننده {invoice.SupplierInvoiceNumber} - پرداخت {payment.PaymentNumber}",
            SourceModule = "Procurement",
            SourceDocumentType = nameof(SupplierPayment),
            SourceDocumentId = sourceDocumentId,
            CreatedByUserId = payment.CreatedByUserId,
            CreatedAtUtc = payment.CreatedAtUtc,
            SubmittedByUserId = payment.CreatedByUserId,
            SubmittedAtUtc = payment.SubmittedAtUtc ?? payment.CreatedAtUtc,
            ApprovedByUserId = payment.ApprovedByUserId,
            ApprovedAtUtc = payment.ApprovedAtUtc
        };
        db.FinanceJournals.Add(journal);
        await db.SaveChangesAsync();

        db.FinanceJournalLines.AddRange(
            new FinanceJournalLine
            {
                CompanyId = CompanyId, JournalId = journal.Id, LineNumber = 1,
                AccountId = payableAccount.Id,
                Description = $"کاهش بدهی تأمین‌کننده {supplier.LegalName}",
                Debit = baseAmount, Credit = 0m, CurrencyCode = payment.CurrencyCode,
                ExchangeRate = exchangeRate, ForeignDebit = payment.Amount, ForeignCredit = 0m,
                CounterpartyCode = supplier.SupplierCode, CounterpartyName = supplier.LegalName,
                DueDate = invoice.DueDateUtc.HasValue ? DateOnly.FromDateTime(invoice.DueDateUtc.Value) : null
            },
            new FinanceJournalLine
            {
                CompanyId = CompanyId, JournalId = journal.Id, LineNumber = 2,
                AccountId = bankGlAccount.Id,
                Description = $"خروج وجه بابت پرداخت {payment.PaymentNumber}",
                Debit = 0m, Credit = baseAmount, CurrencyCode = payment.CurrencyCode,
                ExchangeRate = exchangeRate, ForeignDebit = 0m, ForeignCredit = payment.Amount,
                CounterpartyCode = supplier.SupplierCode, CounterpartyName = supplier.LegalName
            });
        payment.FinanceJournalId = journal.Id;
        payment.ExternalTransactionReference = externalReference;
        await db.SaveChangesAsync();

        // The posting service joins this serializable transaction, so payment state and GL posting commit atomically.
        await journalPosting.PostAsync(journal.Id, UserId);
        payment.Status = SupplierPaymentStatus.Posted;
        payment.PostedByUserId = UserId;
        payment.PostedAtUtc = now;
        db.FinanceAuditEvents.Add(new FinanceAuditEvent
        {
            CompanyId = CompanyId, EntityType = nameof(SupplierPayment),
            EntityId = payment.Id.ToString(), ActionKey = "GeneralLedgerLinked",
            NewValue = $"JournalId={journal.Id};JournalNumber={journal.Number};Amount={payment.Amount};Currency={payment.CurrencyCode}",
            UserId = UserId, OccurredAtUtc = now
        });
        db.ActivityLogs.Add(new PortalActivityLog
        {
            UserId = UserId,
            ActionKey = "finance.payable.payment.posted",
            Description = $"Payment {payment.PaymentNumber} posted with GL journal {journal.Number}; amount {payment.Amount} {payment.CurrencyCode}; external reference {externalReference}.",
            EntityType = nameof(SupplierPayment),
            EntityId = payment.PaymentNumber,
            OccurredAt = now
        });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        TempData["PayablesNotice"] = $"اجرای پرداخت {payment.PaymentNumber} با سند دفتر کل {journal.Number} ثبت شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRejectAsync()
    {
        if (!CanManage(await RoleAsync())) return Forbid();
        var reason = (RejectionReason ?? "").Trim();
        if (reason.Length is < 10 or > 1000) return await InvalidAsync("علت رد باید بین ۱۰ تا ۱۰۰۰ نویسه باشد.");
        var payment = await db.SupplierPayments.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == PaymentRecordId);
        if (payment is null) return NotFound();
        if (payment.Status != SupplierPaymentStatus.Submitted || !SabaWorkPortal.Services.FinanceApprovalPolicy.IsIndependentApprover(payment.CreatedByUserId, UserId))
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
        BankAccountOptions = await db.FinanceBankAccounts.AsNoTracking()
            .Where(x => x.CompanyId == CompanyId && x.IsActive)
            .OrderBy(x => x.CurrencyCode).ThenBy(x => x.BankName).ThenBy(x => x.AccountTitle)
            .Select(x => new SelectListItem(x.BankName + " - " + x.AccountTitle + " (" + x.CurrencyCode + ")", x.Id.ToString()))
            .ToListAsync();

        var invoices = await db.SupplierInvoices.AsNoTracking().Where(x => x.CompanyId == CompanyId && x.Status == SupplierInvoiceStatus.Approved && x.FinanceJournalId != null)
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
