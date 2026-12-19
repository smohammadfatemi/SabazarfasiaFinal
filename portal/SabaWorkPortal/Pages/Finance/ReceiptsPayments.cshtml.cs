using System.ComponentModel.DataAnnotations;
using System.Globalization;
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
public sealed class ReceiptsPaymentsModel(
    PortalDbContext db,
    ICompanyScope companyScope,
    MenuPermissionService menuPermissions) : PageModel
{
    [BindProperty] public PaymentInput Input { get; set; } = new();
    [BindProperty] public int SettleJournalId { get; set; }
    public bool CanManage { get; private set; }
    public IReadOnlyList<SelectListItem> BankOptions { get; private set; } = [];
    public IReadOnlyList<SelectListItem> CashboxOptions { get; private set; } = [];
    public IReadOnlyList<SelectListItem> JournalOptions { get; private set; } = [];
    public IReadOnlyList<PaymentRow> Documents { get; private set; } = [];
    public string? Notice { get; private set; }
    public string? Error { get; private set; }

    public sealed class PaymentInput
    {
        [Required, StringLength(40)] public string DocumentNumber { get; set; } = "";
        public bool IsReceipt { get; set; }
        public FinancePaymentMethod Method { get; set; } = FinancePaymentMethod.BankTransfer;
        public decimal Amount { get; set; }
        [Required, StringLength(3, MinimumLength = 3)] public string CurrencyCode { get; set; } = "IRR";
        [Required] public string DocumentDateJalali { get; set; } = PersianDateFormatter.Format(PersianFiscalCalendar.TehranNow(DateTime.UtcNow));
        public string? DueDateJalali { get; set; }
        public int? BankAccountId { get; set; }
        public int? CashboxId { get; set; }
        [StringLength(100)] public string? InstrumentNumber { get; set; }
        [Required, StringLength(160)] public string CounterpartyName { get; set; } = "";
        [StringLength(80)] public string? CounterpartyCode { get; set; }
        [StringLength(500)] public string? Description { get; set; }
    }

    public sealed record PaymentRow(int Id, string Number, bool IsReceipt, FinancePaymentMethod Method,
        FinancePaymentStatus Status, decimal Amount, string Currency, DateOnly Date, DateOnly? DueDate,
        string Counterparty, string? BankTitle, string? JournalNumber, string? InstrumentNumber);

    private int CompanyId => companyScope.CompanyId is > 0 and int id
        ? id : throw new InvalidOperationException("ابتدا شرکت فعال را انتخاب کنید.");
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    private async Task<bool> CanManageAsync(CancellationToken ct)
    {
        if (User.IsInRole("SuperAdmin")) return true;
        var role = await db.CompanyMemberships.AsNoTracking()
            .Where(x => x.CompanyId == CompanyId && x.UserId == UserId && x.IsActive)
            .Select(x => x.Role).FirstOrDefaultAsync(ct);
        return role is "CompanyAdmin" or "FinanceManager";
    }

    private async Task LoadAsync(CancellationToken ct)
    {
        var companyId = CompanyId;
        CanManage = await CanManageAsync(ct);
        BankOptions = await db.FinanceBankAccounts.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.IsActive)
            .OrderBy(x => x.Code)
            .Select(x => new SelectListItem($"{x.Code} - {x.BankName} - {x.AccountTitle} ({x.CurrencyCode})", x.Id.ToString()))
            .ToListAsync(ct);
        CashboxOptions = await db.FinanceCashboxes.AsNoTracking().Where(x => x.CompanyId == companyId && x.IsActive).OrderBy(x => x.Code).Select(x => new SelectListItem($"{x.Code} - {x.Name} ({x.CurrencyCode})", x.Id.ToString())).ToListAsync(ct);

        JournalOptions = await db.FinanceJournals.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.Status == FinanceJournalStatus.Posted)
            .OrderByDescending(x => x.JournalDate).Take(100)
            .Select(x => new SelectListItem($"{x.Number} - {x.Description}", x.Id.ToString()))
            .ToListAsync(ct);

        Documents = await (
            from document in db.FinancePaymentDocuments.AsNoTracking()
            join bank in db.FinanceBankAccounts.AsNoTracking()
                on new { document.CompanyId, BankId = document.BankAccountId }
                equals new { bank.CompanyId, BankId = (int?)bank.Id } into bankJoin
            from bank in bankJoin.DefaultIfEmpty()
            join cashbox in db.FinanceCashboxes.AsNoTracking() on new { document.CompanyId, CashboxId = document.CashboxId } equals new { cashbox.CompanyId, CashboxId = (int?)cashbox.Id } into cashboxJoin
            from cashbox in cashboxJoin.DefaultIfEmpty()
            join journal in db.FinanceJournals.AsNoTracking()
                on new { document.CompanyId, JournalId = document.JournalId }
                equals new { journal.CompanyId, JournalId = (int?)journal.Id } into journalJoin
            from journal in journalJoin.DefaultIfEmpty()
            where document.CompanyId == companyId
            orderby document.DocumentDate descending, document.Id descending
            select new PaymentRow(document.Id, document.DocumentNumber, document.IsReceipt, document.Method,
                document.Status, document.Amount, document.CurrencyCode, document.DocumentDate, document.DueDate,
                document.CounterpartyName, bank != null ? bank.BankName + " / " + bank.AccountTitle : cashbox == null ? null : cashbox.Name,
                journal == null ? null : journal.Number, document.InstrumentNumber))
            .Take(250).ToListAsync(ct);
    }

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct)) return Forbid();
        Notice = TempData["FinancePaymentNotice"] as string;
        Error = TempData["FinancePaymentError"] as string;
        await LoadAsync(ct);
        return Page();
    }

    public async Task<IActionResult> OnPostCreateAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct)) return Forbid();
        var companyId = CompanyId;
        Input.DocumentNumber = (Input.DocumentNumber ?? "").Trim();
        Input.CurrencyCode = (Input.CurrencyCode ?? "").Trim().ToUpperInvariant();
        Input.CounterpartyName = (Input.CounterpartyName ?? "").Trim();
        Input.InstrumentNumber = string.IsNullOrWhiteSpace(Input.InstrumentNumber) ? null : Input.InstrumentNumber.Trim();
        Input.CounterpartyCode = string.IsNullOrWhiteSpace(Input.CounterpartyCode) ? null : Input.CounterpartyCode.Trim();
        Input.Description = string.IsNullOrWhiteSpace(Input.Description) ? null : Input.Description.Trim();

        if (Input.Amount <= 0m || Input.Amount > 999999999999999.9999m)
            ModelState.AddModelError("Input.Amount", "مبلغ باید بیشتر از صفر و در محدوده مجاز باشد.");

        var hasDocumentDate = TryParseJalali(Input.DocumentDateJalali, out var documentDate);
        DateOnly? dueDate = null;
        if (!string.IsNullOrWhiteSpace(Input.DueDateJalali))
        {
            if (TryParseJalali(Input.DueDateJalali, out var parsedDueDate)) dueDate = parsedDueDate;
            else ModelState.AddModelError("Input.DueDateJalali", "تاریخ سررسید را به‌صورت شمسی و با قالب ۱۴۰۵/۰۹/۲۴ وارد کنید.");
        }
        if (!hasDocumentDate)
            ModelState.AddModelError("Input.DocumentDateJalali", "تاریخ سند را به‌صورت شمسی و با قالب ۱۴۰۵/۰۹/۲۴ وارد کنید.");
        if (dueDate.HasValue && hasDocumentDate && dueDate.GetValueOrDefault() < documentDate)
            ModelState.AddModelError("Input.DueDateJalali", "تاریخ سررسید نباید پیش از تاریخ سند باشد.");
        if (Input.CurrencyCode.Length != 3 || !Input.CurrencyCode.All(char.IsAsciiLetter))
            ModelState.AddModelError("Input.CurrencyCode", "کد ارز باید سه حرف لاتین باشد.");
        if (await db.FinancePaymentDocuments.AnyAsync(x => x.CompanyId == companyId && x.DocumentNumber == Input.DocumentNumber, ct))
            ModelState.AddModelError("Input.DocumentNumber", "شماره رسید/پرداخت در این شرکت تکراری است.");

        FinanceBankAccount? bank = null;
        FinanceCashbox? cashbox = null;
        if (Input.Method == FinancePaymentMethod.Cash)
        {
            if (Input.CashboxId is int cashboxId)
                cashbox = await db.FinanceCashboxes.SingleOrDefaultAsync(x =>
                    x.CompanyId == companyId && x.Id == cashboxId && x.IsActive, ct);
            if (cashbox is null || cashbox.CurrencyCode != Input.CurrencyCode)
                ModelState.AddModelError("Input.CashboxId", "ØµÙ†Ø¯ÙˆÙ‚ Ø¨Ø§ÛŒØ¯ ÙØ¹Ø§Ù„ Ùˆ Ù‡Ù…â€ŒØ§Ø±Ø² Ø³Ù†Ø¯ Ø¨Ø§Ø´Ø¯.");
            Input.BankAccountId = null;
        }
        else
        {
            if (Input.BankAccountId is int bankId)
                bank = await db.FinanceBankAccounts.SingleOrDefaultAsync(x =>
                    x.CompanyId == companyId && x.Id == bankId && x.IsActive, ct);
            if (bank is null || bank.CurrencyCode != Input.CurrencyCode)
                ModelState.AddModelError("Input.BankAccountId", "Ø­Ø³Ø§Ø¨ Ø¨Ø§Ù†Ú©ÛŒ Ø¨Ø§ÛŒØ¯ ÙØ¹Ø§Ù„ Ùˆ Ù‡Ù…â€ŒØ§Ø±Ø² Ø³Ù†Ø¯ Ø¨Ø§Ø´Ø¯.");
            Input.CashboxId = null;
        }
        if (!Enum.IsDefined(Input.Method))
            ModelState.AddModelError("Input.Method", "روش دریافت/پرداخت معتبر نیست.");

        if (!ModelState.IsValid)
        {
            Error = string.Join(" ", ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage));
            await LoadAsync(ct);
            return Page();
        }

        var document = new FinancePaymentDocument
        {
            CompanyId = companyId,
            DocumentNumber = Input.DocumentNumber,
            Method = Input.Method,
            Status = FinancePaymentStatus.Draft,
            IsReceipt = Input.IsReceipt,
            Amount = Input.Amount,
            CurrencyCode = Input.CurrencyCode,
            DocumentDate = documentDate,
            DueDate = dueDate,
            BankAccountId = bank?.Id,
            CashboxId = cashbox?.Id,
            InstrumentNumber = Input.InstrumentNumber,
            CounterpartyName = Input.CounterpartyName,
            CounterpartyCode = Input.CounterpartyCode,
            Description = Input.Description,
            CreatedByUserId = UserId,
            CreatedAtUtc = DateTime.UtcNow
        };
        db.FinancePaymentDocuments.Add(document);
        db.FinanceAuditEvents.Add(new FinanceAuditEvent
        {
            CompanyId = companyId, EntityType = nameof(FinancePaymentDocument), EntityId = Input.DocumentNumber,
            ActionKey = "Created", NewValue = $"{(Input.IsReceipt ? "Receipt" : "Payment")}|{Input.Amount}|{Input.CurrencyCode}|{Input.CounterpartyName}",
            UserId = UserId, OccurredAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync(ct);
        TempData["FinancePaymentNotice"] = "رسید/پرداخت به‌صورت پیش‌نویس ثبت شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostSubmitAsync(int id, CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct)) return Forbid();
        var document = await db.FinancePaymentDocuments.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == id, ct);
        if (document is null) return NotFound();
        if (document.CreatedByUserId != UserId && !await CanManageAsync(ct)) return Forbid();
        if (document.Status != FinancePaymentStatus.Draft)
            return await InvalidAsync("فقط سند پیش‌نویس قابل ارسال برای تأیید است.", ct);
        document.Status = FinancePaymentStatus.PendingApproval;
        AddAudit(document, "Submitted", "Draft", "PendingApproval");
        await db.SaveChangesAsync(ct);
        TempData["FinancePaymentNotice"] = "سند برای تأیید ارسال شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostApproveAsync(int id, CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct) || !await CanManageAsync(ct)) return Forbid();
        var document = await db.FinancePaymentDocuments.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == id, ct);
        if (document is null) return NotFound();
        if (!SabaWorkPortal.Services.FinanceApprovalPolicy.IsIndependentApprover(document.CreatedByUserId, UserId)) return await InvalidAsync("\u0627\u06CC\u062C\u0627\u062F\u06A9\u0646\u0646\u062F\u0647 \u0646\u0645\u06CC\u200C\u062A\u0648\u0627\u0646\u062F \u0633\u0646\u062F \u067E\u0631\u062F\u0627\u062E\u062A \u062E\u0648\u062F \u0631\u0627 \u062A\u0623\u06CC\u06CC\u062F \u06A9\u0646\u062F.", ct);
        if (document.Status != FinancePaymentStatus.PendingApproval) return await InvalidAsync("Payment document is not pending approval.", ct);
        document.Status = FinancePaymentStatus.Approved;
        document.ApprovedByUserId = UserId;
        AddAudit(document, "Approved", "PendingApproval", "Approved");
        await db.SaveChangesAsync(ct);
        TempData["FinancePaymentNotice"] = "سند تأیید شد؛ برای تسویه باید سند حسابداری قطعی به آن پیوند بخورد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostSettleAsync(int id, CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct) || !await CanManageAsync(ct)) return Forbid();
        var companyId = CompanyId;
        var document = await db.FinancePaymentDocuments.SingleOrDefaultAsync(x => x.CompanyId == companyId && x.Id == id, ct);
        if (document is null) return NotFound();
        if (document.Status != FinancePaymentStatus.Approved)
            return await InvalidAsync("فقط سند تأییدشده قابل تسویه است.", ct);
        var journal = await db.FinanceJournals.SingleOrDefaultAsync(x =>
            x.CompanyId == companyId && x.Id == SettleJournalId && x.Status == FinanceJournalStatus.Posted, ct);
        if (journal is null)
            return await InvalidAsync("برای تسویه، سند حسابداری قطعی متعلق به همین شرکت انتخاب کنید.", ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        string settlementAccount;
        if (document.Method == FinancePaymentMethod.Cash)
        {
            if (document.CashboxId is not int cashboxId)
                return await InvalidAsync("\u0635\u0646\u062F\u0648\u0642 \u0633\u0646\u062F \u0646\u0642\u062F\u06CC \u0645\u0634\u062E\u0635 \u0646\u0634\u062F\u0647 \u0627\u0633\u062A.", ct);
            var cashbox = await db.FinanceCashboxes.AsNoTracking().SingleOrDefaultAsync(x =>
                x.CompanyId == companyId && x.Id == cashboxId && x.IsActive
                && x.CurrencyCode == document.CurrencyCode, ct);
            if (cashbox is null)
                return await InvalidAsync("\u0635\u0646\u062F\u0648\u0642 \u0641\u0639\u0627\u0644 \u0648 \u0647\u0645\u200C\u0627\u0631\u0632 \u0633\u0646\u062F \u067E\u06CC\u062F\u0627 \u0646\u0634\u062F.", ct);
            var cashLines = await db.FinanceJournalLines.AsNoTracking()
                .Where(x => x.CompanyId == companyId && x.JournalId == journal.Id
                    && x.AccountId == cashbox.GeneralLedgerAccountId && x.CurrencyCode == document.CurrencyCode)
                .ToListAsync(ct);
            var matchingLines = cashLines.Where(x => FinancePaymentSettlementPolicy.MatchesCashMovement(x, document.CurrencyCode, document.Amount, document.IsReceipt)).ToList();
            if (matchingLines.Count != 1)
                return await InvalidAsync("\u062F\u0631 \u0633\u0646\u062F \u062D\u0633\u0627\u0628\u062F\u0627\u0631\u06CC \u0628\u0627\u06CC\u062F \u062F\u0642\u06CC\u0642\u0627\u064B \u06CC\u06A9 \u0631\u062F\u06CC\u0641 \u0635\u0646\u062F\u0648\u0642 \u0628\u0627 \u0645\u0628\u0644\u063A \u0648 \u062C\u0647\u062A \u0645\u062A\u0646\u0627\u0638\u0631 \u0648\u062C\u0648\u062F \u062F\u0627\u0634\u062A\u0647 \u0628\u0627\u0634\u062F.", ct);
            var cashLine = matchingLines[0];
            if (await db.FinanceCashTransactions.AnyAsync(x => x.CompanyId == companyId
                && x.JournalLineId == cashLine.Id && x.Status == FinanceCashTransactionStatus.Posted, ct))
                return await InvalidAsync("\u0627\u06CC\u0646 \u0631\u062F\u06CC\u0641 \u0633\u0646\u062F \u0642\u0628\u0644\u0627\u064B \u0628\u0647 \u06AF\u0631\u062F\u0634 \u0635\u0646\u062F\u0648\u0642 \u0645\u062A\u0635\u0644 \u0634\u062F\u0647 \u0627\u0633\u062A.", ct);
            db.FinanceCashTransactions.Add(new FinanceCashTransaction
            {
                CompanyId = companyId,
                CashboxId = cashbox.Id,
                Number = $"PAY-{document.Id}",
                Type = document.IsReceipt ? FinanceCashTransactionType.Receipt : FinanceCashTransactionType.Payment,
                Status = FinanceCashTransactionStatus.Posted,
                Amount = document.Amount,
                CurrencyCode = document.CurrencyCode,
                TransactionDate = document.DocumentDate,
                CounterpartyName = document.CounterpartyName,
                Description = document.Description ?? document.DocumentNumber,
                JournalId = journal.Id,
                JournalLineId = cashLine.Id,
                PaymentDocumentId = document.Id,
                CreatedByUserId = document.CreatedByUserId,
                ApprovedByUserId = document.ApprovedByUserId,
                PostedByUserId = UserId,
                CreatedAtUtc = document.CreatedAtUtc,
                PostedAtUtc = DateTime.UtcNow
            });
            settlementAccount = $"Cashbox:{cashbox.Code}";
        }
        else
        {
            if (document.BankAccountId is not int bankId)
                return await InvalidAsync("\u062D\u0633\u0627\u0628 \u0628\u0627\u0646\u06A9\u06CC \u0633\u0646\u062F \u0645\u0634\u062E\u0635 \u0646\u0634\u062F\u0647 \u0627\u0633\u062A.", ct);
            var bank = await db.FinanceBankAccounts.AsNoTracking().SingleOrDefaultAsync(x =>
                x.CompanyId == companyId && x.Id == bankId && x.IsActive
                && x.CurrencyCode == document.CurrencyCode, ct);
            if (bank is null)
                return await InvalidAsync("\u062D\u0633\u0627\u0628 \u0628\u0627\u0646\u06A9\u06CC \u0641\u0639\u0627\u0644 \u0648 \u0647\u0645\u200C\u0627\u0631\u0632 \u0633\u0646\u062F \u067E\u06CC\u062F\u0627 \u0646\u0634\u062F.", ct);
            var bankLines = await db.FinanceJournalLines.AsNoTracking()
                .Where(x => x.CompanyId == companyId && x.JournalId == journal.Id
                    && x.AccountId == bank.GeneralLedgerAccountId && x.CurrencyCode == document.CurrencyCode)
                .ToListAsync(ct);
            var bankDebit = document.CurrencyCode == "IRR" ? bankLines.Sum(x => x.Debit) : bankLines.Sum(x => x.ForeignDebit);
            var bankCredit = document.CurrencyCode == "IRR" ? bankLines.Sum(x => x.Credit) : bankLines.Sum(x => x.ForeignCredit);
            var matchingAmount = document.IsReceipt ? bankDebit - bankCredit : bankCredit - bankDebit;
            if (matchingAmount != document.Amount)
                return await InvalidAsync("\u062C\u0645\u0639 \u06AF\u0631\u062F\u0634 \u062D\u0633\u0627\u0628 \u0628\u0627\u0646\u06A9\u06CC \u0628\u0627 \u0645\u0628\u0644\u063A \u0631\u0633\u06CC\u062F/\u067E\u0631\u062F\u0627\u062E\u062A \u0628\u0631\u0627\u0628\u0631 \u0646\u06CC\u0633\u062A.", ct);
            settlementAccount = $"BankAccount:{bank.Code}";
        }
        document.Status = FinancePaymentStatus.Settled;
        document.JournalId = journal.Id;
        document.SettledAtUtc = DateTime.UtcNow;
        AddAudit(document, "Settled", "Approved", $"Settled|Journal:{journal.Number}|{settlementAccount}|Amount:{document.Amount}");
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        TempData["FinancePaymentNotice"] = "تسویه ثبت و به سند حسابداری قطعی پیوند داده شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostCancelAsync(int id, CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct) || !await CanManageAsync(ct)) return Forbid();
        var document = await db.FinancePaymentDocuments.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == id, ct);
        if (document is null) return NotFound();
        if (document.Status is not (FinancePaymentStatus.Draft or FinancePaymentStatus.PendingApproval))
            return await InvalidAsync("سند تصویب‌شده یا تسویه‌شده قابل لغو مستقیم نیست.", ct);
        var previous = document.Status.ToString();
        document.Status = FinancePaymentStatus.Cancelled;
        AddAudit(document, "Cancelled", previous, "Cancelled");
        await db.SaveChangesAsync(ct);
        TempData["FinancePaymentNotice"] = "سند لغو شد و سابقه آن حفظ گردید.";
        return RedirectToPage();
    }

    private static bool TryParseJalali(string? value, out DateOnly date)
    {
        date = default;
        if (string.IsNullOrWhiteSpace(value)) return false;
        var normalized = value.Trim().Replace('-', '/').Replace('\\', '/')
            .Replace('۰', '0').Replace('۱', '1').Replace('۲', '2').Replace('۳', '3')
            .Replace('۴', '4').Replace('۵', '5').Replace('۶', '6').Replace('۷', '7')
            .Replace('۸', '8').Replace('۹', '9');
        var parts = normalized.Split('/', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 3 || !int.TryParse(parts[0], out var year)
            || !int.TryParse(parts[1], out var month) || !int.TryParse(parts[2], out var day)) return false;
        try
        {
            var calendar = new PersianCalendar();
            date = DateOnly.FromDateTime(calendar.ToDateTime(year, month, day, 0, 0, 0, 0));
            return true;
        }
        catch (ArgumentOutOfRangeException) { return false; }
    }

    private void AddAudit(FinancePaymentDocument document, string action, string previous, string current)
        => db.FinanceAuditEvents.Add(new FinanceAuditEvent
        {
            CompanyId = document.CompanyId, EntityType = nameof(FinancePaymentDocument),
            EntityId = document.DocumentNumber, ActionKey = action, PreviousValue = previous,
            NewValue = current, UserId = UserId, OccurredAtUtc = DateTime.UtcNow
        });

    private async Task<IActionResult> InvalidAsync(string message, CancellationToken ct)
    {
        Error = message;
        await LoadAsync(ct);
        return Page();
    }
}