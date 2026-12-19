using System.Globalization;
using System.Numerics;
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
public sealed class ChecksModel(
    PortalDbContext db,
    ICompanyScope companyScope,
    MenuPermissionService menuPermissions) : PageModel
{
    [BindProperty] public CheckBookInput Book { get; set; } = new();
    [BindProperty] public CheckInput Check { get; set; } = new();
    [BindProperty] public int TransitionCheckId { get; set; }
    [BindProperty] public int NewStatus { get; set; }
    [BindProperty] public string? EffectiveDateJalali { get; set; }
    [BindProperty] public string? StatusReason { get; set; }
    [BindProperty] public string? ReferenceNumber { get; set; }

    public bool CanManage { get; private set; }
    public IReadOnlyList<SelectListItem> BankAccounts { get; private set; } = [];
    public IReadOnlyList<SelectListItem> CheckBooks { get; private set; } = [];
    public IReadOnlyList<CheckBookRow> Books { get; private set; } = [];
    public IReadOnlyList<CheckRow> Checks { get; private set; } = [];
    public IReadOnlyList<HistoryRow> History { get; private set; } = [];
    public string? Notice { get; private set; }
    public string? Error { get; private set; }

    public sealed class CheckBookInput
    {
        public int BankAccountId { get; set; }
        public string BookNumber { get; set; } = "";
        public string? Series { get; set; }
        public string StartNumber { get; set; } = "";
        public string EndNumber { get; set; } = "";
        public string? IssuedDateJalali { get; set; }
        public string? BranchName { get; set; }
    }

    public sealed class CheckInput
    {
        public int Type { get; set; } = (int)FinanceCheckType.Issued;
        public int? CheckBookId { get; set; }
        public int? BankAccountId { get; set; }
        public string? CheckNumber { get; set; }
        public string? Series { get; set; }
        public string? SerialNumber { get; set; }
        public string? SayadNumber { get; set; }
        public decimal Amount { get; set; }
        public string CurrencyCode { get; set; } = "IRR";
        public string? IssueDateJalali { get; set; }
        public string DueDateJalali { get; set; } = FormatJalali(DateOnly.FromDateTime(DateTime.Today));
        public string? DrawerOrPayee { get; set; }
        public string? BankName { get; set; }
        public string? BranchName { get; set; }
        public string? BranchCode { get; set; }
        public string? Description { get; set; }
    }

    public sealed record CheckBookRow(
        int Id, string BookNumber, string BankName, string AccountTitle, string Currency,
        string Series, string StartNumber, string EndNumber, string? NextNumber,
        FinanceCheckBookStatus Status, string? BranchName, int IssuedCount);

    public sealed record CheckRow(
        int Id, FinanceCheckType Type, FinanceCheckStatus Status, string CheckNumber,
        string? Series, string? SayadNumber, decimal Amount, string Currency,
        string DueDateJalali, string? Counterparty, string BankName, string? BookNumber);

    public sealed record HistoryRow(
        int CheckId, string CheckNumber, FinanceCheckStatus? PreviousStatus,
        FinanceCheckStatus NewStatus, string EffectiveDateJalali,
        string? ReferenceNumber, string? Reason, DateTime ChangedAtUtc);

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

        BankAccounts = await db.FinanceBankAccounts.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.IsActive)
            .OrderBy(x => x.Code)
            .Select(x => new SelectListItem(x.Code + " - " + x.BankName + " / " + x.AccountTitle, x.Id.ToString()))
            .ToListAsync(ct);

        CheckBooks = await db.FinanceCheckBooks.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.Status == FinanceCheckBookStatus.Active)
            .OrderBy(x => x.BookNumber)
            .Select(x => new SelectListItem(x.BookNumber + " - " + x.Series, x.Id.ToString()))
            .ToListAsync(ct);

        Books = await (
            from book in db.FinanceCheckBooks.AsNoTracking()
            join bank in db.FinanceBankAccounts.AsNoTracking()
                on new { book.CompanyId, BankAccountId = book.BankAccountId }
                equals new { bank.CompanyId, BankAccountId = bank.Id }
            where book.CompanyId == companyId
            orderby book.CreatedAtUtc descending
            select new CheckBookRow(book.Id, book.BookNumber, bank.BankName, bank.AccountTitle,
                bank.CurrencyCode, book.Series ?? "", book.StartNumber, book.EndNumber,
                book.NextNumber, book.Status, book.BranchName,
                db.FinanceChecks.Count(c => c.CompanyId == companyId && c.CheckBookId == book.Id)))
            .Take(100).ToListAsync(ct);

        Checks = await (
            from check in db.FinanceChecks.AsNoTracking()
            join bank in db.FinanceBankAccounts.AsNoTracking()
                on new { check.CompanyId, BankAccountId = check.BankAccountId }
                equals new { bank.CompanyId, BankAccountId = (int?)bank.Id }
            join book in db.FinanceCheckBooks.AsNoTracking()
                on new { check.CompanyId, CheckBookId = check.CheckBookId }
                equals new { book.CompanyId, CheckBookId = (int?)book.Id } into bookJoin
            from book in bookJoin.DefaultIfEmpty()
            where check.CompanyId == companyId
            orderby check.CreatedAtUtc descending
            select new CheckRow(check.Id, check.Type, check.Status, check.CheckNumber,
                check.Series, check.SayadNumber, check.Amount, check.CurrencyCode,
                FormatJalali(check.DueDate), check.DrawerOrPayee, bank.BankName,
                book == null ? null : book.BookNumber))
            .Take(250).ToListAsync(ct);

        History = await (
            from history in db.FinanceCheckStatusHistories.AsNoTracking()
            join check in db.FinanceChecks.AsNoTracking()
                on new { history.CompanyId, CheckId = history.CheckId }
                equals new { check.CompanyId, CheckId = check.Id }
            where history.CompanyId == companyId
            orderby history.ChangedAtUtc descending
            select new HistoryRow(check.Id, check.CheckNumber, history.PreviousStatus,
                history.NewStatus, FormatJalali(history.EffectiveDate),
                history.ReferenceNumber, history.Reason, history.ChangedAtUtc))
            .Take(300).ToListAsync(ct);
    }

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct)) return Forbid();
        Notice = TempData["FinanceChecksNotice"] as string;
        Error = TempData["FinanceChecksError"] as string;
        await LoadAsync(ct);
        return Page();
    }

    public async Task<IActionResult> OnPostCreateBookAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct) || !await CanManageAsync(ct))
            return Forbid();

        var companyId = CompanyId;
        Book.BookNumber = (Book.BookNumber ?? "").Trim();
        if (string.IsNullOrWhiteSpace(Book.BookNumber)) ModelState.AddModelError("Book.BookNumber", "\u0634\u0645\u0627\u0631\u0647 \u062F\u0641\u062A\u0631\u0686\u0647 \u0627\u0644\u0632\u0627\u0645\u06CC \u0627\u0633\u062A.");
        Book.Series = string.IsNullOrWhiteSpace(Book.Series) ? null : Book.Series.Trim();
        Book.StartNumber = NormalizeDigits((Book.StartNumber ?? "").Trim());
        Book.EndNumber = NormalizeDigits((Book.EndNumber ?? "").Trim());
        Book.BranchName = string.IsNullOrWhiteSpace(Book.BranchName) ? null : Book.BranchName.Trim();

        var bank = await db.FinanceBankAccounts.SingleOrDefaultAsync(x =>
            x.CompanyId == companyId && x.Id == Book.BankAccountId && x.IsActive, ct);

        if (bank is null) ModelState.AddModelError("Book.BankAccountId", "حساب بانکی فعال را انتخاب کنید.");
        if (!BigInteger.TryParse(Book.StartNumber, out var start) || start < 0)
            ModelState.AddModelError("Book.StartNumber", "شماره شروع دفترچه معتبر نیست.");
        if (!BigInteger.TryParse(Book.EndNumber, out var end) || end < 0)
            ModelState.AddModelError("Book.EndNumber", "شماره پایان دفترچه معتبر نیست.");
        if (BigInteger.TryParse(Book.StartNumber, out start) && BigInteger.TryParse(Book.EndNumber, out end) && end < start)
            ModelState.AddModelError("Book.EndNumber", "شماره پایان نباید از شماره شروع کمتر باشد.");
        if (await db.FinanceCheckBooks.AnyAsync(x =>
            x.CompanyId == companyId && x.BankAccountId == Book.BankAccountId && x.BookNumber == Book.BookNumber, ct))
            ModelState.AddModelError("Book.BookNumber", "شماره دفترچه برای این حساب قبلاً ثبت شده است.");

        if (!ModelState.IsValid)
        {
            Error = string.Join(" ", ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage));
            await LoadAsync(ct);
            return Page();
        }

        DateOnly? issuedDate = null;
        if (!string.IsNullOrWhiteSpace(Book.IssuedDateJalali))
        {
            if (!TryParseJalali(Book.IssuedDateJalali, out var parsed))
            {
                Error = "تاریخ تحویل دفترچه معتبر نیست.";
                await LoadAsync(ct);
                return Page();
            }
            issuedDate = parsed;
        }

        var entity = new FinanceCheckBook
        {
            CompanyId = companyId,
            BankAccountId = bank!.Id,
            BookNumber = Book.BookNumber,
            Series = Book.Series,
            StartNumber = Book.StartNumber,
            EndNumber = Book.EndNumber,
            NextNumber = Book.StartNumber,
            Status = FinanceCheckBookStatus.Active,
            IssuedDate = issuedDate,
            BranchName = Book.BranchName,
            CreatedByUserId = UserId
        };
        db.FinanceCheckBooks.Add(entity);
        db.FinanceAuditEvents.Add(new FinanceAuditEvent
        {
            CompanyId = companyId, EntityType = nameof(FinanceCheckBook), EntityId = Book.BookNumber,
            ActionKey = "Created", NewValue = $"{bank.Code}|{Book.StartNumber}-{Book.EndNumber}|{Book.Series}",
            UserId = UserId, OccurredAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync(ct);
        TempData["FinanceChecksNotice"] = "دفترچه چک ثبت شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostCreateCheckAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct) || !await CanManageAsync(ct))
            return Forbid();

        var companyId = CompanyId;
        var type = (FinanceCheckType)Check.Type;
        if (!Enum.IsDefined(type)) ModelState.AddModelError("Check.Type", "نوع چک معتبر نیست.");
        if (Check.Amount <= 0) ModelState.AddModelError("Check.Amount", "مبلغ چک باید مثبت باشد.");

        var currency = (Check.CurrencyCode ?? "").Trim().ToUpperInvariant();
        if (currency.Length != 3 || !currency.All(char.IsAsciiLetter))
            ModelState.AddModelError("Check.CurrencyCode", "کد ارز باید سه حرف لاتین باشد.");

        if (!TryParseJalali(Check.DueDateJalali, out var dueDate))
            ModelState.AddModelError("Check.DueDateJalali", "تاریخ سررسید معتبر نیست.");

        DateOnly? issueDate = null;
        if (!string.IsNullOrWhiteSpace(Check.IssueDateJalali))
        {
            if (TryParseJalali(Check.IssueDateJalali, out var parsedIssue)) issueDate = parsedIssue;
            else ModelState.AddModelError("Check.IssueDateJalali", "تاریخ صدور معتبر نیست.");
        }
        if (type == FinanceCheckType.Issued && issueDate is null) ModelState.AddModelError("Check.IssueDateJalali", "\u062A\u0627\u0631\u06CC\u062E \u0635\u062F\u0648\u0631 \u0686\u06A9 \u0627\u0644\u0632\u0627\u0645\u06CC \u0627\u0633\u062A.");
        if (issueDate is not null && TryParseJalali(Check.DueDateJalali, out var validatedDueDate) && validatedDueDate < issueDate.Value) ModelState.AddModelError("Check.DueDateJalali", "\u0633\u0631\u0631\u0633\u06CC\u062F \u0646\u0628\u0627\u06CC\u062F \u0642\u0628\u0644 \u0627\u0632 \u062A\u0627\u0631\u06CC\u062E \u0635\u062F\u0648\u0631 \u0628\u0627\u0634\u062F.");

        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        FinanceBankAccount? bank = null;
        FinanceCheckBook? book = null;
        string checkNumber = string.Empty;

        if (type == FinanceCheckType.Issued)
        {
            book = Check.CheckBookId is > 0
                ? await db.FinanceCheckBooks.SingleOrDefaultAsync(x =>
                    x.CompanyId == companyId && x.Id == Check.CheckBookId && x.Status == FinanceCheckBookStatus.Active, ct)
                : null;
            if (book is null)
                ModelState.AddModelError("Check.CheckBookId", "برای چک صادره دفترچه فعال انتخاب کنید.");
            else
            {
                bank = await db.FinanceBankAccounts.SingleOrDefaultAsync(x =>
                    x.CompanyId == companyId && x.Id == book.BankAccountId && x.IsActive, ct);
                checkNumber = NormalizeDigits(book.NextNumber ?? book.StartNumber);
                if (!BigInteger.TryParse(checkNumber, out var next) ||
                    !BigInteger.TryParse(book.EndNumber, out var end) || next > end)
                    ModelState.AddModelError("Check.CheckBookId", "شماره‌های دفترچه تمام شده است.");
                if (await db.FinanceChecks.AnyAsync(x =>
                    x.CompanyId == companyId && x.CheckBookId == book.Id && x.CheckNumber == checkNumber, ct))
                    ModelState.AddModelError("Check.CheckBookId", "شماره بعدی دفترچه قبلاً استفاده شده است.");
            }
        }
        else
        {
            bank = Check.BankAccountId is > 0
                ? await db.FinanceBankAccounts.SingleOrDefaultAsync(x =>
                    x.CompanyId == companyId && x.Id == Check.BankAccountId && x.IsActive, ct)
                : null;
            if (bank is null) ModelState.AddModelError("Check.BankAccountId", "حساب بانکی فعال را انتخاب کنید.");
            checkNumber = NormalizeDigits((Check.CheckNumber ?? "").Trim());
            if (string.IsNullOrWhiteSpace(checkNumber))
                ModelState.AddModelError("Check.CheckNumber", "شماره چک دریافتی الزامی است.");
            if (await db.FinanceChecks.AnyAsync(x =>
                x.CompanyId == companyId && x.BankAccountId == Check.BankAccountId && x.CheckNumber == checkNumber && x.CheckBookId == null, ct))
                ModelState.AddModelError("Check.CheckNumber", "این شماره چک دریافتی قبلاً ثبت شده است.");
        }

        if (bank is not null && bank.CurrencyCode != currency)
            ModelState.AddModelError("Check.CurrencyCode", "ارز چک با ارز حساب بانکی یکسان نیست.");

        if (!ModelState.IsValid || bank is null)
        {
            Error = string.Join(" ", ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage));
            await LoadAsync(ct);
            return Page();
        }

        var initialStatus = type == FinanceCheckType.Issued
            ? FinanceCheckStatus.Issued : FinanceCheckStatus.Received;
        var entity = new FinanceCheck
        {
            CompanyId = companyId,
            Type = type,
            Status = initialStatus,
            CheckBookId = book?.Id,
            BankAccountId = bank.Id,
            CheckNumber = checkNumber,
            Series = string.IsNullOrWhiteSpace(Check.Series) ? book?.Series : Check.Series.Trim(),
            SerialNumber = string.IsNullOrWhiteSpace(Check.SerialNumber) ? null : Check.SerialNumber.Trim(),
            SayadNumber = string.IsNullOrWhiteSpace(Check.SayadNumber) ? null : NormalizeDigits(Check.SayadNumber.Trim()),
            Amount = Check.Amount,
            CurrencyCode = currency,
            IssueDate = issueDate,
            DueDate = dueDate,
            DrawerOrPayee = string.IsNullOrWhiteSpace(Check.DrawerOrPayee) ? null : Check.DrawerOrPayee.Trim(),
            BankName = string.IsNullOrWhiteSpace(Check.BankName) ? bank.BankName : Check.BankName.Trim(),
            BranchName = string.IsNullOrWhiteSpace(Check.BranchName) ? null : Check.BranchName.Trim(),
            BranchCode = string.IsNullOrWhiteSpace(Check.BranchCode) ? null : Check.BranchCode.Trim(),
            Description = string.IsNullOrWhiteSpace(Check.Description) ? null : Check.Description.Trim(),
            CreatedByUserId = UserId
        };

        db.FinanceChecks.Add(entity);
        await db.SaveChangesAsync(ct);
        db.FinanceCheckStatusHistories.Add(new FinanceCheckStatusHistory
        {
            CompanyId = companyId, CheckId = entity.Id,
            PreviousStatus = null, NewStatus = initialStatus,
            EffectiveDate = issueDate ?? DateOnly.FromDateTime(DateTime.Today),
            ChangedByUserId = UserId, Reason = "ثبت اولیه چک"
        });
        db.FinanceAuditEvents.Add(new FinanceAuditEvent
        {
            CompanyId = companyId, EntityType = nameof(FinanceCheck), EntityId = checkNumber,
            ActionKey = "Created", NewValue = $"{type}|{initialStatus}|{entity.Amount}|{currency}",
            UserId = UserId, OccurredAtUtc = DateTime.UtcNow
        });

        if (book is not null)
        {
            var next = BigInteger.Parse(checkNumber);
            var end = BigInteger.Parse(book.EndNumber);
            book.NextNumber = (next + 1).ToString().PadLeft(book.EndNumber.Length, '0');
            if (next >= end) book.Status = FinanceCheckBookStatus.Exhausted;
        }

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        TempData["FinanceChecksNotice"] = "چک ثبت شد و وضعیت اولیه آن در سوابق گردش ذخیره گردید.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostTransitionAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct) || !await CanManageAsync(ct))
            return Forbid();

        if (!Enum.IsDefined((FinanceCheckStatus)NewStatus))
            return await InvalidAsync("وضعیت انتخاب‌شده معتبر نیست.", ct);

        var companyId = CompanyId;
        var check = await db.FinanceChecks.SingleOrDefaultAsync(x =>
            x.CompanyId == companyId && x.Id == TransitionCheckId, ct);
        if (check is null) return NotFound();

        var next = (FinanceCheckStatus)NewStatus;
        if (!CanTransition(check.Type, check.Status, next))
            return await InvalidAsync("این تغییر وضعیت در گردش مجاز چک تعریف نشده است.", ct);

        if (next is FinanceCheckStatus.Returned or FinanceCheckStatus.Bounced or FinanceCheckStatus.Cancelled or FinanceCheckStatus.Voided
            && string.IsNullOrWhiteSpace(StatusReason))
            return await InvalidAsync("برای برگشت، عدم وصول یا ابطال، ثبت علت الزامی است.", ct);

        var effectiveDate = DateOnly.FromDateTime(DateTime.Today);
        if (!string.IsNullOrWhiteSpace(EffectiveDateJalali) && !TryParseJalali(EffectiveDateJalali, out effectiveDate))
            return await InvalidAsync("تاریخ مؤثر تغییر وضعیت معتبر نیست.", ct);

        var previous = check.Status;
        check.Status = next;
        db.FinanceCheckStatusHistories.Add(new FinanceCheckStatusHistory
        {
            CompanyId = companyId, CheckId = check.Id,
            PreviousStatus = previous, NewStatus = next,
            EffectiveDate = effectiveDate,
            ReferenceNumber = string.IsNullOrWhiteSpace(ReferenceNumber) ? null : ReferenceNumber.Trim(),
            Reason = string.IsNullOrWhiteSpace(StatusReason) ? null : StatusReason.Trim(),
            ChangedByUserId = UserId,
            ChangedAtUtc = DateTime.UtcNow
        });
        db.FinanceAuditEvents.Add(new FinanceAuditEvent
        {
            CompanyId = companyId, EntityType = nameof(FinanceCheck), EntityId = check.CheckNumber,
            ActionKey = "StatusChanged", PreviousValue = previous.ToString(), NewValue = next.ToString(),
            UserId = UserId, OccurredAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync(ct);
        TempData["FinanceChecksNotice"] = "وضعیت چک تغییر کرد و سابقه آن ثبت شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostCloseBookAsync(int id, CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct) || !await CanManageAsync(ct))
            return Forbid();

        var book = await db.FinanceCheckBooks.SingleOrDefaultAsync(x =>
            x.CompanyId == CompanyId && x.Id == id, ct);
        if (book is null) return NotFound();
        if (book.Status is FinanceCheckBookStatus.Closed or FinanceCheckBookStatus.Cancelled)
            return await InvalidAsync("دفترچه قبلاً بسته یا لغو شده است.", ct);

        book.Status = FinanceCheckBookStatus.Closed;
        db.FinanceAuditEvents.Add(new FinanceAuditEvent
        {
            CompanyId = CompanyId, EntityType = nameof(FinanceCheckBook), EntityId = book.BookNumber,
            ActionKey = "Closed", PreviousValue = FinanceCheckBookStatus.Active.ToString(),
            NewValue = FinanceCheckBookStatus.Closed.ToString(), UserId = UserId, OccurredAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync(ct);
        TempData["FinanceChecksNotice"] = "دفترچه بسته شد؛ شماره‌های باقی‌مانده قابل صدور نیستند.";
        return RedirectToPage();
    }

    private async Task<IActionResult> InvalidAsync(string message, CancellationToken ct)
    {
        TempData["FinanceChecksError"] = message;
        await LoadAsync(ct);
        return Page();
    }

    public string CheckStatusLabel(FinanceCheckStatus? status) => status switch
    {
        null => "â€”",
        FinanceCheckStatus.Draft => "\u067E\u06CC\u0634\u200C\u0646\u0648\u06CC\u0633",
        FinanceCheckStatus.Issued => "\u0635\u0627\u062F\u0631\u0634\u062F\u0647",
        FinanceCheckStatus.Received => "\u062F\u0631\u06CC\u0627\u0641\u062A\u200C\u0634\u062F\u0647",
        FinanceCheckStatus.Endorsed => "\u0638\u0647\u0631\u0646\u0648\u06CC\u0633\u06CC\u200C\u0634\u062F\u0647",
        FinanceCheckStatus.Deposited => "\u0648\u0627\u0631\u06CC\u0632\u0634\u062F\u0647",
        FinanceCheckStatus.Presented => "\u0627\u0631\u0627\u0626\u0647\u200C\u0634\u062F\u0647",
        FinanceCheckStatus.Collected => "\u0648\u0635\u0648\u0644\u200C\u0634\u062F\u0647",
        FinanceCheckStatus.Returned => "\u0628\u0631\u06AF\u0634\u062A\u200C\u062E\u0648\u0631\u062F\u0647",
        FinanceCheckStatus.Bounced => "\u0639\u062F\u0645 \u0648\u0635\u0648\u0644",
        FinanceCheckStatus.Cancelled => "\u0644\u063A\u0648\u0634\u062F\u0647",
        FinanceCheckStatus.Voided => "\u0628\u0627\u0637\u0644\u200C\u0634\u062F\u0647",
        _ => status.ToString() ?? ""
    };

    public string CheckBookStatusLabel(FinanceCheckBookStatus status) => status switch
    {
        FinanceCheckBookStatus.Active => "\u0641\u0639\u0627\u0644",
        FinanceCheckBookStatus.Closed => "\u0628\u0633\u062A\u0647",
        FinanceCheckBookStatus.Exhausted => "\u062A\u0645\u0627\u0645\u200C\u0634\u062F\u0647",
        FinanceCheckBookStatus.Cancelled => "\u0644\u063A\u0648\u0634\u062F\u0647",
        _ => status.ToString()
    };
    public static bool CanTransition(FinanceCheckType type, FinanceCheckStatus current, FinanceCheckStatus next)
    {
        if (current == next) return false;
        if (type == FinanceCheckType.Issued)
        {
            return current switch
            {
                FinanceCheckStatus.Draft => next is FinanceCheckStatus.Issued or FinanceCheckStatus.Cancelled,
                FinanceCheckStatus.Issued => next is FinanceCheckStatus.Deposited or FinanceCheckStatus.Presented or FinanceCheckStatus.Cancelled or FinanceCheckStatus.Voided,
                FinanceCheckStatus.Deposited => next is FinanceCheckStatus.Presented or FinanceCheckStatus.Collected or FinanceCheckStatus.Returned or FinanceCheckStatus.Bounced,
                FinanceCheckStatus.Presented => next is FinanceCheckStatus.Collected or FinanceCheckStatus.Returned or FinanceCheckStatus.Bounced,
                FinanceCheckStatus.Returned or FinanceCheckStatus.Bounced => next is FinanceCheckStatus.Issued or FinanceCheckStatus.Cancelled,
                _ => false
            };
        }

        return current switch
        {
            FinanceCheckStatus.Draft => next is FinanceCheckStatus.Received or FinanceCheckStatus.Cancelled,
            FinanceCheckStatus.Received => next is FinanceCheckStatus.Endorsed or FinanceCheckStatus.Deposited or FinanceCheckStatus.Returned or FinanceCheckStatus.Cancelled,
            FinanceCheckStatus.Endorsed => next is FinanceCheckStatus.Deposited or FinanceCheckStatus.Presented,
            FinanceCheckStatus.Deposited => next is FinanceCheckStatus.Presented or FinanceCheckStatus.Collected or FinanceCheckStatus.Returned or FinanceCheckStatus.Bounced,
            FinanceCheckStatus.Presented => next is FinanceCheckStatus.Collected or FinanceCheckStatus.Returned or FinanceCheckStatus.Bounced,
            FinanceCheckStatus.Returned or FinanceCheckStatus.Bounced => next is FinanceCheckStatus.Deposited or FinanceCheckStatus.Cancelled,
            _ => false
        };
    }

    private static string NormalizeDigits(string value)
    {
        var chars = value.ToCharArray();
        for (var i = 0; i < chars.Length; i++)
        {
            if (chars[i] is >= '۰' and <= '۹') chars[i] = (char)('0' + chars[i] - '۰');
            else if (chars[i] is >= '٠' and <= '٩') chars[i] = (char)('0' + chars[i] - '٠');
        }
        return new string(chars);
    }

    public static bool TryParseJalali(string? value, out DateOnly date)
    {
        date = default;
        var normalized = NormalizeDigits((value ?? "").Trim());
        var parts = normalized.Split(new[] { '/', '-', '.' }, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 3 ||
            !int.TryParse(parts[0], out var year) ||
            !int.TryParse(parts[1], out var month) ||
            !int.TryParse(parts[2], out var day)) return false;

        try
        {
            if (year < 1700)
            {
                var calendar = new PersianCalendar();
                date = DateOnly.FromDateTime(calendar.ToDateTime(year, month, day, 0, 0, 0, 0));
            }
            else
            {
                date = new DateOnly(year, month, day);
            }
            return true;
        }
        catch (ArgumentOutOfRangeException) { return false; }
    }

    public static string FormatJalali(DateOnly date)
    {
        var calendar = new PersianCalendar();
        var value = date.ToDateTime(TimeOnly.MinValue);
        var formatted = $"{calendar.GetYear(value):0000}/{calendar.GetMonth(value):00}/{calendar.GetDayOfMonth(value):00}";
        return formatted
            .Replace('0', '۰').Replace('1', '۱').Replace('2', '۲').Replace('3', '۳').Replace('4', '۴')
            .Replace('5', '۵').Replace('6', '۶').Replace('7', '۷').Replace('8', '۸').Replace('9', '۹');
    }
}
