using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text.RegularExpressions;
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
public sealed class BankAccountsModel(
    PortalDbContext db,
    ICompanyScope companyScope,
    MenuPermissionService menuPermissions) : PageModel
{
    [BindProperty] public BankAccountInput Input { get; set; } = new();
    public bool CanManage { get; private set; }
    public IReadOnlyList<SelectListItem> LedgerAccountOptions { get; private set; } = [];
    public IReadOnlyList<BankAccountRow> Accounts { get; private set; } = [];
    public string? Notice { get; private set; }
    public string? Error { get; private set; }

    public sealed class BankAccountInput
    {
        [Required, StringLength(32)] public string Code { get; set; } = "";
        [Required, StringLength(120)] public string BankName { get; set; } = "";
        [Required, StringLength(160)] public string AccountTitle { get; set; } = "";
        [StringLength(64)] public string? AccountNumberMasked { get; set; }
        [StringLength(34)] public string? Iban { get; set; }
        [Required, StringLength(3, MinimumLength = 3)] public string CurrencyCode { get; set; } = "IRR";
        [Range(1, int.MaxValue)] public int GeneralLedgerAccountId { get; set; }
    }

    public sealed record BankAccountRow(
        int Id, string Code, string BankName, string AccountTitle,
        string? AccountNumberMasked, string? Iban, string CurrencyCode,
        string LedgerCode, string LedgerName, bool IsActive);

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
        LedgerAccountOptions = await db.FinanceAccounts.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.IsActive && x.IsPosting
                && x.AccountType == FinanceAccountType.Asset)
            .OrderBy(x => x.Code)
            .Select(x => new SelectListItem(x.Code + " - " + x.Name, x.Id.ToString()))
            .ToListAsync(ct);

        Accounts = await (
            from bank in db.FinanceBankAccounts.AsNoTracking()
            join account in db.FinanceAccounts.AsNoTracking()
                on new { bank.CompanyId, AccountId = bank.GeneralLedgerAccountId }
                equals new { account.CompanyId, AccountId = account.Id }
            where bank.CompanyId == companyId
            orderby bank.Code
            select new BankAccountRow(bank.Id, bank.Code, bank.BankName, bank.AccountTitle,
                bank.AccountNumberMasked, bank.Iban, bank.CurrencyCode, account.Code, account.Name, bank.IsActive))
            .ToListAsync(ct);
    }

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct)) return Forbid();
        Notice = TempData["FinanceBankNotice"] as string;
        Error = TempData["FinanceBankError"] as string;
        await LoadAsync(ct);
        return Page();
    }

    public async Task<IActionResult> OnPostCreateAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct) || !await CanManageAsync(ct))
            return Forbid();

        var companyId = CompanyId;
        Input.Code = (Input.Code ?? "").Trim().ToUpperInvariant();
        Input.BankName = (Input.BankName ?? "").Trim();
        Input.AccountTitle = (Input.AccountTitle ?? "").Trim();
        Input.CurrencyCode = (Input.CurrencyCode ?? "").Trim().ToUpperInvariant();
        Input.Iban = string.IsNullOrWhiteSpace(Input.Iban) ? null : Regex.Replace(Input.Iban.Trim().ToUpperInvariant(), @"\s+", "");
        Input.AccountNumberMasked = string.IsNullOrWhiteSpace(Input.AccountNumberMasked) ? null : Input.AccountNumberMasked.Trim();

        if (!Regex.IsMatch(Input.CurrencyCode, "^[A-Z]{3}$"))
            ModelState.AddModelError("Input.CurrencyCode", "کد ارز باید سه حرف لاتین باشد.");
        if (Input.Iban is not null && !Regex.IsMatch(Input.Iban, "^[A-Z]{2}[0-9A-Z]{13,32}$"))
            ModelState.AddModelError("Input.Iban", "شناسه شبا/IBAN معتبر نیست.");
        if (Input.AccountNumberMasked is { Length: > 4 } number
            && Regex.IsMatch(number, "^[0-9 -]+$"))
            ModelState.AddModelError("Input.AccountNumberMasked", "شماره کامل حساب را ذخیره نکنید؛ فقط نسخه پوشانده‌شده مانند ****1234 مجاز است.");

        if (await db.FinanceBankAccounts.AnyAsync(x => x.CompanyId == companyId && x.Code == Input.Code, ct))
            ModelState.AddModelError("Input.Code", "کد حساب بانکی در این شرکت تکراری است.");

        var ledgerAccount = await db.FinanceAccounts.SingleOrDefaultAsync(x =>
            x.CompanyId == companyId && x.Id == Input.GeneralLedgerAccountId
            && x.IsActive && x.IsPosting && x.AccountType == FinanceAccountType.Asset, ct);
        if (ledgerAccount is null)
            ModelState.AddModelError("Input.GeneralLedgerAccountId", "حساب دفتر کل باید فعال، ثبت‌پذیر و از نوع دارایی باشد.");

        if (!ModelState.IsValid)
        {
            Error = string.Join(" ", ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage));
            await LoadAsync(ct);
            return Page();
        }

        var bank = new FinanceBankAccount
        {
            CompanyId = companyId,
            Code = Input.Code,
            BankName = Input.BankName,
            AccountTitle = Input.AccountTitle,
            AccountNumberMasked = Input.AccountNumberMasked,
            Iban = Input.Iban,
            CurrencyCode = Input.CurrencyCode,
            GeneralLedgerAccountId = ledgerAccount!.Id,
            IsActive = true
        };
        db.FinanceBankAccounts.Add(bank);
        db.FinanceAuditEvents.Add(new FinanceAuditEvent
        {
            CompanyId = companyId, EntityType = nameof(FinanceBankAccount), EntityId = Input.Code,
            ActionKey = "Created", NewValue = $"{Input.BankName}|{Input.AccountTitle}|{Input.CurrencyCode}|GL:{ledgerAccount.Code}",
            UserId = UserId, OccurredAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync(ct);
        TempData["FinanceBankNotice"] = "حساب بانکی/صندوق ثبت شد و به سرفصل دفتر کل متصل گردید.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostToggleActiveAsync(int id, CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct) || !await CanManageAsync(ct))
            return Forbid();

        var companyId = CompanyId;
        var bank = await db.FinanceBankAccounts.SingleOrDefaultAsync(x => x.CompanyId == companyId && x.Id == id, ct);
        if (bank is null) return NotFound();

        if (bank.IsActive)
        {
            var hasOpenGenericDocuments = await db.FinancePaymentDocuments.AnyAsync(x =>
                x.CompanyId == companyId && x.BankAccountId == id
                && x.Status != FinancePaymentStatus.Settled && x.Status != FinancePaymentStatus.Cancelled, ct);
            var hasSupplierPaymentHistory = await db.SupplierPayments.AnyAsync(x =>
                x.CompanyId == companyId && x.BankAccountId == id, ct);
            if (hasOpenGenericDocuments || hasSupplierPaymentHistory)
            {
                TempData["FinanceBankError"] = "این حساب به اسناد خزانه یا سابقه پرداخت تأمین‌کننده متصل است؛ ابتدا گردش‌های مرتبط را تعیین تکلیف کنید.";
                return RedirectToPage();
            }
        }

        var previous = bank.IsActive;
        bank.IsActive = !bank.IsActive;
        db.FinanceAuditEvents.Add(new FinanceAuditEvent
        {
            CompanyId = companyId, EntityType = nameof(FinanceBankAccount), EntityId = bank.Code,
            ActionKey = bank.IsActive ? "Reactivated" : "Deactivated",
            PreviousValue = previous.ToString(), NewValue = bank.IsActive.ToString(),
            UserId = UserId, OccurredAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync(ct);
        TempData["FinanceBankNotice"] = bank.IsActive ? "حساب بانکی فعال شد." : "حساب بانکی غیرفعال شد.";
        return RedirectToPage();
    }
}
