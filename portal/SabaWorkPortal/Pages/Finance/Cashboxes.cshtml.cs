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
public sealed class CashboxesModel(PortalDbContext db, ICompanyScope scope, MenuPermissionService permissions) : PageModel
{
    [BindProperty] public int CashboxId { get; set; }
    [BindProperty] public string Code { get; set; } = "";
    [BindProperty] public string Name { get; set; } = "";
    [BindProperty] public string Currency { get; set; } = "IRR";
    [BindProperty] public int AccountId { get; set; }
    [BindProperty] public string Number { get; set; } = "";
    [BindProperty] public int Type { get; set; } = 1;
    [BindProperty] public decimal Amount { get; set; }
    [BindProperty] public string? Party { get; set; }
    [BindProperty] public string? Description { get; set; }
    [BindProperty] public int JournalId { get; set; }
    [BindProperty] public long JournalLineId { get; set; }

    public bool CanManage { get; private set; }
    public IReadOnlyList<SelectListItem> Accounts { get; private set; } = [];
    public IReadOnlyList<SelectListItem> CashboxOptions { get; private set; } = [];
    public IReadOnlyList<SelectListItem> Journals { get; private set; } = [];
    public IReadOnlyList<CashboxRow> Cashboxes { get; private set; } = [];
    public IReadOnlyList<TransactionRow> Transactions { get; private set; } = [];
    public string? Notice { get; private set; }
    public string? Error { get; private set; }

    public sealed record CashboxRow(int Id, string Code, string Name, string Currency, string LedgerCode, string LedgerName, bool Active, decimal Balance);
    public sealed record TransactionRow(int Id, string Number, string Cashbox, FinanceCashTransactionType Type, FinanceCashTransactionStatus Status, decimal Amount, string Currency, string? Party, string? Journal);

    private int CompanyId => scope.CompanyId is > 0 and int id ? id : throw new InvalidOperationException("No active company.");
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
        Accounts = await db.FinanceAccounts.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.IsActive && x.IsPosting && x.AccountType == FinanceAccountType.Asset)
            .OrderBy(x => x.Code).Select(x => new SelectListItem(x.Code + " - " + x.Name, x.Id.ToString())).ToListAsync(ct);
        CashboxOptions = await db.FinanceCashboxes.AsNoTracking().Where(x => x.CompanyId == companyId && x.IsActive)
            .OrderBy(x => x.Code).Select(x => new SelectListItem(x.Code + " - " + x.Name, x.Id.ToString())).ToListAsync(ct);
        Journals = await db.FinanceJournals.AsNoTracking().Where(x => x.CompanyId == companyId && x.Status == FinanceJournalStatus.Posted)
            .OrderByDescending(x => x.JournalDate).Take(100).Select(x => new SelectListItem(x.Number + " - " + x.Description, x.Id.ToString())).ToListAsync(ct);

        var boxes = await (from b in db.FinanceCashboxes.AsNoTracking()
            join a in db.FinanceAccounts.AsNoTracking() on new { b.CompanyId, AccountId = b.GeneralLedgerAccountId } equals new { a.CompanyId, AccountId = a.Id }
            where b.CompanyId == companyId orderby b.Code
            select new { b.Id, b.Code, b.Name, b.CurrencyCode, LedgerCode = a.Code, LedgerName = a.Name, b.IsActive }).ToListAsync(ct);
        var movements = await db.FinanceCashTransactions.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.Status == FinanceCashTransactionStatus.Posted)
            .GroupBy(x => x.CashboxId)
            .Select(g => new { Id = g.Key,
                Receipts = g.Where(x => x.Type == FinanceCashTransactionType.Receipt || x.Type == FinanceCashTransactionType.TransferIn).Sum(x => (decimal?)x.Amount) ?? 0m,
                Payments = g.Where(x => x.Type == FinanceCashTransactionType.Payment || x.Type == FinanceCashTransactionType.TransferOut).Sum(x => (decimal?)x.Amount) ?? 0m })
            .ToListAsync(ct);
        Cashboxes = boxes.Select(b => {
            var movement = movements.SingleOrDefault(x => x.Id == b.Id);
            return new CashboxRow(b.Id, b.Code, b.Name, b.CurrencyCode, b.LedgerCode, b.LedgerName, b.IsActive,
                (movement?.Receipts ?? 0m) - (movement?.Payments ?? 0m));
        }).ToList();

        Transactions = await (from t in db.FinanceCashTransactions.AsNoTracking()
            join b in db.FinanceCashboxes.AsNoTracking() on new { t.CompanyId, CashboxId = t.CashboxId } equals new { b.CompanyId, CashboxId = b.Id }
            join j in db.FinanceJournals.AsNoTracking() on new { t.CompanyId, JournalId = t.JournalId } equals new { j.CompanyId, JournalId = (int?)j.Id } into journalJoin
            from j in journalJoin.DefaultIfEmpty()
            where t.CompanyId == companyId orderby t.CreatedAtUtc descending
            select new TransactionRow(t.Id, t.Number, b.Name, t.Type, t.Status, t.Amount, t.CurrencyCode, t.CounterpartyName, j == null ? null : j.Number))
            .Take(200).ToListAsync(ct);
    }

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (!await permissions.CanAccessAsync(User, "Finance", ct)) return Forbid();
        Notice = TempData["CashboxNotice"] as string;
        Error = TempData["CashboxError"] as string;
        await LoadAsync(ct);
        return Page();
    }

    public async Task<IActionResult> OnPostCreateCashboxAsync(CancellationToken ct)
    {
        if (!await permissions.CanAccessAsync(User, "Finance", ct) || !await CanManageAsync(ct)) return Forbid();
        var companyId = CompanyId;
        Code = (Code ?? "").Trim().ToUpperInvariant();
        Name = (Name ?? "").Trim();
        Currency = (Currency ?? "").Trim().ToUpperInvariant();
        if (Currency.Length != 3 || !Currency.All(char.IsAsciiLetter)) ModelState.AddModelError(nameof(Currency), "Invalid currency code.");
        if (await db.FinanceCashboxes.AnyAsync(x => x.CompanyId == companyId && x.Code == Code, ct)) ModelState.AddModelError(nameof(Code), "Cashbox code already exists.");
        var account = await db.FinanceAccounts.SingleOrDefaultAsync(x => x.CompanyId == companyId && x.Id == AccountId && x.IsActive && x.IsPosting && x.AccountType == FinanceAccountType.Asset, ct);
        if (account is null || (account.CurrencyCode != null && account.CurrencyCode != Currency)) ModelState.AddModelError(nameof(AccountId), "Select an active asset posting account with matching currency.");
        if (!ModelState.IsValid) { Error = "Invalid cashbox details."; await LoadAsync(ct); return Page(); }
        db.FinanceCashboxes.Add(new FinanceCashbox { CompanyId = companyId, Code = Code, Name = Name, CurrencyCode = Currency, GeneralLedgerAccountId = account!.Id, IsActive = true });
        db.FinanceAuditEvents.Add(new FinanceAuditEvent { CompanyId = companyId, EntityType = nameof(FinanceCashbox), EntityId = Code, ActionKey = "Created", NewValue = $"{Name}|{Currency}|GL:{account.Code}", UserId = UserId, OccurredAtUtc = DateTime.UtcNow });
        await db.SaveChangesAsync(ct);
        TempData["CashboxNotice"] = "Cashbox created.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostCreateTransactionAsync(CancellationToken ct)
    {
        if (!await permissions.CanAccessAsync(User, "Finance", ct)) return Forbid();
        var companyId = CompanyId;
        Number = (Number ?? "").Trim();
        Currency = (Currency ?? "").Trim().ToUpperInvariant();
        Party = string.IsNullOrWhiteSpace(Party) ? null : Party.Trim();
        Description = string.IsNullOrWhiteSpace(Description) ? null : Description.Trim();
        var cashbox = await db.FinanceCashboxes.SingleOrDefaultAsync(x => x.CompanyId == companyId && x.Id == CashboxId && x.IsActive, ct);
        if (cashbox is null || cashbox.CurrencyCode != Currency) ModelState.AddModelError(nameof(CashboxId), "Select an active cashbox in the selected currency.");
        if (Type is not 1 and not 2) ModelState.AddModelError(nameof(Type), "Only receipt or payment is allowed.");
        if (Amount <= 0) ModelState.AddModelError(nameof(Amount), "Amount must be positive.");
        if (await db.FinanceCashTransactions.AnyAsync(x => x.CompanyId == companyId && x.Number == Number, ct)) ModelState.AddModelError(nameof(Number), "Transaction number already exists.");
        if (!ModelState.IsValid) { Error = "Invalid cash transaction."; await LoadAsync(ct); return Page(); }
        db.FinanceCashTransactions.Add(new FinanceCashTransaction { CompanyId = companyId, CashboxId = cashbox!.Id, Number = Number, Type = (FinanceCashTransactionType)Type, Status = FinanceCashTransactionStatus.Draft, Amount = Amount, CurrencyCode = Currency, TransactionDate = DateOnly.FromDateTime(DateTime.UtcNow), CounterpartyName = Party, Description = Description, CreatedByUserId = UserId });
        db.FinanceAuditEvents.Add(new FinanceAuditEvent { CompanyId = companyId, EntityType = nameof(FinanceCashTransaction), EntityId = Number, ActionKey = "Created", NewValue = $"{Type}|{Amount}|{Currency}|{cashbox.Code}", UserId = UserId, OccurredAtUtc = DateTime.UtcNow });
        await db.SaveChangesAsync(ct);
        TempData["CashboxNotice"] = "Draft cash transaction saved.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostSubmitAsync(int id, CancellationToken ct)
    {
        if (!await permissions.CanAccessAsync(User, "Finance", ct)) return Forbid();
        var t = await db.FinanceCashTransactions.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == id, ct);
        if (t is null) return NotFound();
        if (t.CreatedByUserId != UserId && !await CanManageAsync(ct)) return Forbid();
        if (t.Status != FinanceCashTransactionStatus.Draft) return await InvalidAsync("Only draft can be submitted.", ct);
        t.Status = FinanceCashTransactionStatus.PendingApproval; Audit(t, "Submitted", "Draft", "PendingApproval");
        await db.SaveChangesAsync(ct); return RedirectToPage();
    }

    public async Task<IActionResult> OnPostApproveAsync(int id, CancellationToken ct)
    {
        if (!await permissions.CanAccessAsync(User, "Finance", ct) || !await CanManageAsync(ct)) return Forbid();
        var t = await db.FinanceCashTransactions.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == id, ct);
        if (t is null) return NotFound();
        if (!SabaWorkPortal.Services.FinanceApprovalPolicy.IsIndependentApprover(t.CreatedByUserId, UserId)) return await InvalidAsync("\u0627\u06CC\u062C\u0627\u062F\u06A9\u0646\u0646\u062F\u0647 \u0646\u0645\u06CC\u200C\u062A\u0648\u0627\u0646\u062F \u062A\u0631\u0627\u06A9\u0646\u0634 \u0635\u0646\u062F\u0648\u0642 \u062E\u0648\u062F \u0631\u0627 \u062A\u0623\u06CC\u06CC\u062F \u06A9\u0646\u062F.", ct);
        if (t.Status != FinanceCashTransactionStatus.PendingApproval) return await InvalidAsync("Only pending transaction can be approved.", ct);
        t.Status = FinanceCashTransactionStatus.Approved; t.ApprovedByUserId = UserId; Audit(t, "Approved", "PendingApproval", "Approved");
        await db.SaveChangesAsync(ct); return RedirectToPage();
    }

    public async Task<IActionResult> OnPostPostAsync(int id, CancellationToken ct)
    {
        if (!await permissions.CanAccessAsync(User, "Finance", ct) || !await CanManageAsync(ct)) return Forbid();
        var companyId = CompanyId;
        var t = await db.FinanceCashTransactions.SingleOrDefaultAsync(x => x.CompanyId == companyId && x.Id == id, ct);
        if (t is null) return NotFound();
        if (t.Status != FinanceCashTransactionStatus.Approved) return await InvalidAsync("Only approved transactions can be posted.", ct);
        var cashbox = await db.FinanceCashboxes.AsNoTracking().SingleOrDefaultAsync(x => x.CompanyId == companyId && x.Id == t.CashboxId && x.IsActive, ct);
        var journal = await db.FinanceJournals.AsNoTracking().SingleOrDefaultAsync(x => x.CompanyId == companyId && x.Id == JournalId && x.Status == FinanceJournalStatus.Posted, ct);
        if (cashbox is null || journal is null) return await InvalidAsync("Select a posted journal and active cashbox.", ct);
        var line = await db.FinanceJournalLines.AsNoTracking().SingleOrDefaultAsync(x => x.CompanyId == companyId && x.Id == JournalLineId && x.JournalId == JournalId && x.AccountId == cashbox.GeneralLedgerAccountId && x.CurrencyCode == t.CurrencyCode, ct);
        if (line is null) return await InvalidAsync("Journal line does not belong to this cashbox account.", ct);
        var debit = t.CurrencyCode == "IRR" ? line.Debit : line.ForeignDebit;
        var credit = t.CurrencyCode == "IRR" ? line.Credit : line.ForeignCredit;
        var matchedAmount = t.Type == FinanceCashTransactionType.Receipt ? debit - credit : credit - debit;
        if (matchedAmount != t.Amount) return await InvalidAsync("Journal amount or direction does not match.", ct);
        if (await db.FinanceCashTransactions.AnyAsync(x => x.CompanyId == companyId && x.JournalLineId == JournalLineId && x.Status == FinanceCashTransactionStatus.Posted, ct)) return await InvalidAsync("Journal line is already linked.", ct);
        t.JournalId = JournalId; t.JournalLineId = JournalLineId; t.Status = FinanceCashTransactionStatus.Posted; t.PostedByUserId = UserId; t.PostedAtUtc = DateTime.UtcNow;
        Audit(t, "Posted", "Approved", $"Journal:{journal.Number}|Line:{line.Id}");
        await db.SaveChangesAsync(ct);
        TempData["CashboxNotice"] = "Cash transaction posted.";
        return RedirectToPage();
    }

    private void Audit(FinanceCashTransaction t, string action, string previous, string next) =>
        db.FinanceAuditEvents.Add(new FinanceAuditEvent { CompanyId = t.CompanyId, EntityType = nameof(FinanceCashTransaction), EntityId = t.Number, ActionKey = action, PreviousValue = previous, NewValue = next, UserId = UserId, OccurredAtUtc = DateTime.UtcNow });

    private async Task<IActionResult> InvalidAsync(string message, CancellationToken ct)
    {
        TempData["CashboxError"] = message;
        await LoadAsync(ct);
        return Page();
    }
}
