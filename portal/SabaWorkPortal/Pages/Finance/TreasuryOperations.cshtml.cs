using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.VisualBasic.FileIO;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Finance;

[Authorize]
public sealed class TreasuryOperationsModel(PortalDbContext db, ICompanyScope companyScope, MenuPermissionService menuPermissions) : PageModel
{
    [BindProperty] public CheckBookInput Book { get; set; } = new();
    [BindProperty] public CheckInput Check { get; set; } = new();
    [BindProperty] public StatementInput Statement { get; set; } = new();
    [BindProperty] public IFormFile? StatementCsv { get; set; }
    [BindProperty] public int SelectedCheckId { get; set; }
    [BindProperty] public FinanceCheckStatus NewCheckStatus { get; set; }
    [BindProperty] public string? StatusReason { get; set; }
    [BindProperty] public string? StatusReference { get; set; }
    [BindProperty] public int SelectedStatementId { get; set; }
    [BindProperty] public int SelectedReconciliationId { get; set; }
    [BindProperty] public long SelectedStatementLineId { get; set; }
    [BindProperty] public long SelectedJournalLineId { get; set; }

    public IReadOnlyList<StatementLineRow> UnmatchedLines { get; private set; } = [];
    public sealed record StatementLineRow(long Id, string StatementNumber, int LineNumber,
        DateOnly TransactionDate, string? Reference, string? Description, decimal Debit,
        decimal Credit, IReadOnlyList<SelectListItem> Candidates);

    public bool CanManage { get; private set; }
    public IReadOnlyList<SelectListItem> BankOptions { get; private set; } = [];
    public IReadOnlyList<SelectListItem> BookOptions { get; private set; } = [];
    public IReadOnlyList<FinanceCheckBook> Books { get; private set; } = [];
    public IReadOnlyList<FinanceCheck> Checks { get; private set; } = [];
    public IReadOnlyList<FinanceBankStatement> Statements { get; private set; } = [];
    public IReadOnlyList<FinanceBankReconciliation> Reconciliations { get; private set; } = [];
    public string? Notice { get; private set; }
    public string? Error { get; private set; }

    private int CompanyId => companyScope.CompanyId is > 0 and int id ? id : throw new InvalidOperationException("ابتدا شرکت فعال را انتخاب کنید.");
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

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
        public FinanceCheckType Type { get; set; } = FinanceCheckType.Issued;
        public int? CheckBookId { get; set; }
        public int? BankAccountId { get; set; }
        public string CheckNumber { get; set; } = "";
        public string? Series { get; set; }
        public string? SayadNumber { get; set; }
        public decimal Amount { get; set; }
        public string CurrencyCode { get; set; } = "IRR";
        public string DueDateJalali { get; set; } = PersianDateFormatter.Today;
        public string? IssueDateJalali { get; set; }
        public string? DrawerOrPayee { get; set; }
        public string? Description { get; set; }
    }
    public sealed class StatementInput
    {
        public int BankAccountId { get; set; }
        public string StatementNumber { get; set; } = "";
        public string PeriodStartJalali { get; set; } = "";
        public string PeriodEndJalali { get; set; } = PersianDateFormatter.Today;
        public decimal OpeningBalance { get; set; }
        public decimal ClosingBalance { get; set; }
    }

    public static string CheckStatusName(FinanceCheckStatus value) => value switch
    {
        FinanceCheckStatus.Draft => "پیش‌نویس", FinanceCheckStatus.Issued => "صادرشده",
        FinanceCheckStatus.Received => "دریافت‌شده", FinanceCheckStatus.Endorsed => "ظهرنویسی‌شده",
        FinanceCheckStatus.Deposited => "واگذار‌شده به بانک", FinanceCheckStatus.Presented => "ارائه‌شده",
        FinanceCheckStatus.Collected => "وصول‌شده", FinanceCheckStatus.Returned => "عودت‌شده",
        FinanceCheckStatus.Bounced => "برگشت‌خورده", FinanceCheckStatus.Cancelled => "لغوشده",
        FinanceCheckStatus.Voided => "باطل‌شده", _ => "نامشخص"
    };
    public static string StatementStatusName(FinanceBankStatementStatus value) => value switch
    {
        FinanceBankStatementStatus.Draft => "پیش‌نویس", FinanceBankStatementStatus.Imported => "واردشده",
        FinanceBankStatementStatus.Reconciling => "در حال تطبیق", FinanceBankStatementStatus.Reconciled => "تطبیق‌شده",
        FinanceBankStatementStatus.Closed => "بسته‌شده", _ => "نامشخص"
    };
    public static string ReconciliationStatusName(FinanceBankReconciliationStatus value) => value switch
    {
        FinanceBankReconciliationStatus.Draft => "پیش‌نویس", FinanceBankReconciliationStatus.InProgress => "در حال بررسی",
        FinanceBankReconciliationStatus.Completed => "تکمیل‌شده", FinanceBankReconciliationStatus.Approved => "تأییدشده",
        FinanceBankReconciliationStatus.Reopened => "بازگشایی‌شده", _ => "نامشخص"
    };

    private async Task<bool> CanManageAsync(CancellationToken ct)
    {
        if (User.IsInRole("SuperAdmin")) return true;
        var role = await db.CompanyMemberships.AsNoTracking().Where(x => x.CompanyId == CompanyId && x.UserId == UserId && x.IsActive).Select(x => x.Role).FirstOrDefaultAsync(ct);
        return role is "CompanyAdmin" or "FinanceManager";
    }

    private async Task LoadAsync(CancellationToken ct)
    {
        var c = CompanyId;
        CanManage = await CanManageAsync(ct);
        BankOptions = await db.FinanceBankAccounts.AsNoTracking().Where(x => x.CompanyId == c && x.IsActive).OrderBy(x => x.Code)
            .Select(x => new SelectListItem(x.Code + " - " + x.BankName + " - " + x.AccountTitle, x.Id.ToString())).ToListAsync(ct);
        Books = await db.FinanceCheckBooks.AsNoTracking().Where(x => x.CompanyId == c).OrderByDescending(x => x.CreatedAtUtc).Take(100).ToListAsync(ct);
        BookOptions = Books.Where(x => x.Status == FinanceCheckBookStatus.Active).Select(x => new SelectListItem(x.BookNumber + " (" + x.StartNumber + " تا " + x.EndNumber + ")", x.Id.ToString())).ToList();
        Checks = await db.FinanceChecks.AsNoTracking().Where(x => x.CompanyId == c).OrderByDescending(x => x.CreatedAtUtc).Take(250).ToListAsync(ct);
        Statements = await db.FinanceBankStatements.AsNoTracking().Where(x => x.CompanyId == c).OrderByDescending(x => x.CreatedAtUtc).Take(100).ToListAsync(ct);
        Reconciliations = await db.FinanceBankReconciliations.AsNoTracking().Where(x => x.CompanyId == c).OrderByDescending(x => x.CreatedAtUtc).Take(100).ToListAsync(ct);

        var unmatched = await (from line in db.FinanceBankStatementLines.AsNoTracking()
            join statement in db.FinanceBankStatements.AsNoTracking()
                on new { line.CompanyId, line.StatementId } equals new { statement.CompanyId, StatementId = statement.Id }
            join bank in db.FinanceBankAccounts.AsNoTracking()
                on new { statement.CompanyId, statement.BankAccountId } equals new { bank.CompanyId, BankAccountId = bank.Id }
            where line.CompanyId == c && line.Status == FinanceBankStatementLineStatus.Unmatched
            orderby statement.PeriodEnd descending, line.LineNumber
            select new { line.Id, statement.StatementNumber, line.LineNumber, line.TransactionDate,
                line.ExternalReference, line.Description, line.Debit, line.Credit, bank.GeneralLedgerAccountId })
            .Take(200).ToListAsync(ct);

        var lineRows = new List<StatementLineRow>();
        foreach (var line in unmatched)
        {
            var candidates = await (from journalLine in db.FinanceJournalLines.AsNoTracking()
                join journal in db.FinanceJournals.AsNoTracking()
                    on new { journalLine.CompanyId, journalLine.JournalId } equals new { journal.CompanyId, JournalId = journal.Id }
                where journalLine.CompanyId == c
                    && journalLine.AccountId == line.GeneralLedgerAccountId
                    && journal.Status == FinanceJournalStatus.Posted
                    && journal.JournalDate >= line.TransactionDate.AddDays(-3)
                    && journal.JournalDate <= line.TransactionDate.AddDays(3)
                    && journalLine.Debit == line.Credit
                    && journalLine.Credit == line.Debit
                    && !db.FinanceBankStatementLines.Any(m => m.CompanyId == c
                        && m.Status == FinanceBankStatementLineStatus.Matched
                        && m.JournalLineId == journalLine.Id)
                orderby journal.JournalDate descending, journal.Number
                select new { journalLine.Id, journal.Number, journal.JournalDate, journalLine.LineNumber, journalLine.Description })
                .Take(30).ToListAsync(ct);
            var options = candidates.Select(x => new SelectListItem(
                $"{x.Number} | {PersianDateFormatter.Format(x.JournalDate.ToDateTime(TimeOnly.MinValue))} | ردیف {x.LineNumber} | {x.Description}",
                x.Id.ToString())).ToArray();
            lineRows.Add(new StatementLineRow(line.Id, line.StatementNumber, line.LineNumber,
                line.TransactionDate, line.ExternalReference, line.Description, line.Debit, line.Credit, options));
        }
        UnmatchedLines = lineRows;
    }

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct)) return Forbid();
        Notice = TempData["TreasuryNotice"] as string;
        Error = TempData["TreasuryError"] as string;
        await LoadAsync(ct);
        return Page();
    }

    public async Task<IActionResult> OnPostCreateBookAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct) || !await CanManageAsync(ct)) return Forbid();
        var c = CompanyId;
        Book.BookNumber = (Book.BookNumber ?? "").Trim();
        Book.StartNumber = (Book.StartNumber ?? "").Trim();
        Book.EndNumber = (Book.EndNumber ?? "").Trim();
        if (Book.StartNumber.Length == 0 || Book.EndNumber.Length == 0 || !long.TryParse(Book.StartNumber, out var first) || !long.TryParse(Book.EndNumber, out var last) || last < first || last - first > 10000)
            return await InvalidAsync("بازه شماره برگ‌های دسته‌چک معتبر نیست.", ct);
        var bank = await db.FinanceBankAccounts.SingleOrDefaultAsync(x => x.CompanyId == c && x.Id == Book.BankAccountId && x.IsActive, ct);
        if (bank is null || string.IsNullOrWhiteSpace(Book.BookNumber)) return await InvalidAsync("حساب بانکی و شماره دسته‌چک معتبر الزامی است.", ct);
        if (await db.FinanceCheckBooks.AnyAsync(x => x.CompanyId == c && x.BankAccountId == bank.Id && x.BookNumber == Book.BookNumber, ct)) return await InvalidAsync("شماره دسته‌چک تکراری است.", ct);
        DateOnly? issue = null;
        if (!string.IsNullOrWhiteSpace(Book.IssuedDateJalali)) { if (!TryJalali(Book.IssuedDateJalali, out var issued)) return await InvalidAsync("ØªØ§Ø±ÛŒØ® Ø¯Ø±ÛŒØ§ÙØª Ø¯Ø³ØªÙ‡â€ŒÚ†Ú© Ø´Ù…Ø³ÛŒ Ù…Ø¹ØªØ¨Ø± Ù†ÛŒØ³Øª.", ct); issue = issued; }
        db.FinanceCheckBooks.Add(new FinanceCheckBook { CompanyId=c, BankAccountId=bank.Id, BookNumber=Book.BookNumber, Series=Book.Series?.Trim(), StartNumber=Book.StartNumber, EndNumber=Book.EndNumber, NextNumber=Book.StartNumber, IssuedDate=issue, BranchName=Book.BranchName?.Trim(), CreatedByUserId=UserId });
        await db.SaveChangesAsync(ct);
        TempData["TreasuryNotice"]="دسته‌چک ثبت شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostCreateCheckAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct) || !await CanManageAsync(ct)) return Forbid();
        var c=CompanyId; Check.CheckNumber=(Check.CheckNumber??"").Trim(); Check.CurrencyCode=(Check.CurrencyCode??"").Trim().ToUpperInvariant();
        if (Check.Amount<=0 || Check.Amount>999999999999999.9999m || !TryJalali(Check.DueDateJalali,out var due)) return await InvalidAsync("مبلغ یا تاریخ سررسید چک معتبر نیست.",ct);
        DateOnly? issue=null;
        if(!string.IsNullOrWhiteSpace(Check.IssueDateJalali)){if(!TryJalali(Check.IssueDateJalali,out var d))return await InvalidAsync("تاریخ صدور شمسی معتبر نیست.",ct);issue=d;}
        FinanceCheckBook? book=null; FinanceBankAccount? bank=null;
        if(Check.CheckBookId is int bid)
        {
            book=await db.FinanceCheckBooks.SingleOrDefaultAsync(x=>x.CompanyId==c&&x.Id==bid&&x.Status==FinanceCheckBookStatus.Active,ct);
            if(book is null || Check.Type!=FinanceCheckType.Issued || !long.TryParse(Check.CheckNumber,out var n) || !long.TryParse(book.NextNumber,out var next) || !long.TryParse(book.EndNumber,out var end) || n!=next || n>end)
                return await InvalidAsync("شماره چک باید دقیقاً شماره بعدی دسته‌چک فعال باشد.",ct);
            bank=await db.FinanceBankAccounts.SingleOrDefaultAsync(x=>x.CompanyId==c&&x.Id==book.BankAccountId&&x.IsActive,ct);
            if(bank is null)return await InvalidAsync("حساب بانکی دسته‌چک فعال نیست.",ct);
        }
        else if(Check.BankAccountId is int bankId) bank=await db.FinanceBankAccounts.SingleOrDefaultAsync(x=>x.CompanyId==c&&x.Id==bankId&&x.IsActive,ct);
        if(bank is null || bank.CurrencyCode!=Check.CurrencyCode)return await InvalidAsync("حساب بانکی فعال و هم‌ارز چک را انتخاب کنید.",ct);
        if(await db.FinanceChecks.AnyAsync(x=>x.CompanyId==c&&x.CheckNumber==Check.CheckNumber&&(x.BankAccountId==bank.Id||x.CheckBookId==Check.CheckBookId),ct))return await InvalidAsync("شماره چک تکراری است.",ct);
        if(!string.IsNullOrWhiteSpace(Check.SayadNumber)&&await db.FinanceChecks.AnyAsync(x=>x.CompanyId==c&&x.SayadNumber==Check.SayadNumber,ct))return await InvalidAsync("شناسه صیادی تکراری است.",ct);
        await using var tx=await db.Database.BeginTransactionAsync(ct);
        var entity=new FinanceCheck{CompanyId=c,Type=Check.Type,Status=Check.Type==FinanceCheckType.Issued?FinanceCheckStatus.Issued:FinanceCheckStatus.Received,CheckBookId=book?.Id,BankAccountId=bank.Id,CheckNumber=Check.CheckNumber,Series=Check.Series,Amount=Check.Amount,CurrencyCode=Check.CurrencyCode,IssueDate=issue,DueDate=due,DrawerOrPayee=Check.DrawerOrPayee,Description=Check.Description,SayadNumber=Check.SayadNumber,CreatedByUserId=UserId};
        db.FinanceChecks.Add(entity); await db.SaveChangesAsync(ct);
        db.FinanceCheckStatusHistories.Add(new FinanceCheckStatusHistory{CompanyId=c,CheckId=entity.Id,PreviousStatus=null,NewStatus=entity.Status,EffectiveDate=issue??due,Reason="ثبت اولیه چک",ChangedByUserId=UserId});
        if(book is not null){var next=long.Parse(book.NextNumber!)+1;book.NextNumber=next.ToString().PadLeft(book.NextNumber!.Length,'0');if(next>long.Parse(book.EndNumber))book.Status=FinanceCheckBookStatus.Exhausted;}
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        TempData["TreasuryNotice"]="چک ثبت شد و سابقه وضعیت آن ایجاد گردید."; return RedirectToPage();
    }

    public async Task<IActionResult> OnPostChangeCheckStatusAsync(CancellationToken ct)
    {
        if(!await menuPermissions.CanAccessAsync(User,"Finance",ct)||!await CanManageAsync(ct))return Forbid();
        var c=CompanyId; var check=await db.FinanceChecks.SingleOrDefaultAsync(x=>x.CompanyId==c&&x.Id==SelectedCheckId,ct); if(check is null)return NotFound();
        var allowed=check.Status switch{
            FinanceCheckStatus.Issued=>new[]{FinanceCheckStatus.Presented,FinanceCheckStatus.Cancelled,FinanceCheckStatus.Voided},
            FinanceCheckStatus.Received=>new[]{FinanceCheckStatus.Endorsed,FinanceCheckStatus.Deposited,FinanceCheckStatus.Returned,FinanceCheckStatus.Cancelled},
            FinanceCheckStatus.Endorsed=>new[]{FinanceCheckStatus.Deposited,FinanceCheckStatus.Returned},
            FinanceCheckStatus.Deposited=>new[]{FinanceCheckStatus.Presented,FinanceCheckStatus.Collected,FinanceCheckStatus.Returned,FinanceCheckStatus.Bounced},
            FinanceCheckStatus.Presented=>new[]{FinanceCheckStatus.Collected,FinanceCheckStatus.Returned,FinanceCheckStatus.Bounced},
            FinanceCheckStatus.Returned=>new[]{FinanceCheckStatus.Deposited,FinanceCheckStatus.Cancelled},
            _=>Array.Empty<FinanceCheckStatus>()};
        if(!allowed.Contains(NewCheckStatus)||NewCheckStatus==check.Status)return await InvalidAsync("تغییر وضعیت انتخاب‌شده مجاز نیست.",ct);
        var old=check.Status; check.Status=NewCheckStatus;
        db.FinanceCheckStatusHistories.Add(new FinanceCheckStatusHistory{CompanyId=c,CheckId=check.Id,PreviousStatus=old,NewStatus=NewCheckStatus,EffectiveDate=PersianFiscalCalendar.Today(DateTime.UtcNow),ReferenceNumber=StatusReference,Reason=StatusReason,ChangedByUserId=UserId});
        await db.SaveChangesAsync(ct); TempData["TreasuryNotice"]="وضعیت چک تغییر کرد و در تاریخچه ثبت شد."; return RedirectToPage();
    }

    public async Task<IActionResult> OnPostImportStatementAsync(CancellationToken ct)
    {
        if(!await menuPermissions.CanAccessAsync(User,"Finance",ct)||!await CanManageAsync(ct))return Forbid();
        var c=CompanyId; Statement.StatementNumber=(Statement.StatementNumber??"").Trim();
        if(StatementCsv is null||StatementCsv.Length==0||StatementCsv.Length>5*1024*1024||!TryJalali(Statement.PeriodStartJalali,out var start)||!TryJalali(Statement.PeriodEndJalali,out var end)||end<start||Statement.ClosingBalance<0)
            return await InvalidAsync("فایل CSV، دوره شمسی و مانده‌های صورت‌حساب را بررسی کنید (حداکثر ۵ مگابایت).",ct);
        var bank=await db.FinanceBankAccounts.SingleOrDefaultAsync(x=>x.CompanyId==c&&x.Id==Statement.BankAccountId&&x.IsActive,ct); if(bank is null||string.IsNullOrWhiteSpace(Statement.StatementNumber))return await InvalidAsync("حساب بانکی و شماره صورت‌حساب معتبر الزامی است.",ct);
        if(await db.FinanceBankStatements.AnyAsync(x=>x.CompanyId==c&&x.BankAccountId==bank.Id&&x.StatementNumber==Statement.StatementNumber,ct))return await InvalidAsync("شماره صورت‌حساب بانکی تکراری است.",ct);
        var parsed=new List<FinanceBankStatementLine>();
        try
        {
            using var reader=new StreamReader(StatementCsv.OpenReadStream(),System.Text.Encoding.UTF8,detectEncodingFromByteOrderMarks:true);
            foreach(var p in ParseCsvRecords(reader))
            {
                var number=parsed.Count+1;
                if(p.All(string.IsNullOrWhiteSpace))continue;
                if(number==1&&p[0].Contains("date",StringComparison.OrdinalIgnoreCase))continue;
                if(p.Length<5||!TryJalali(p[0],out var date)||!decimal.TryParse(p[3],NumberStyles.Number,CultureInfo.InvariantCulture,out var debit)||!decimal.TryParse(p[4],NumberStyles.Number,CultureInfo.InvariantCulture,out var credit)||debit<0||credit<0||(debit>0&&credit>0)||(debit==0&&credit==0))return await InvalidAsync("ساختار ردیف "+number+" معتبر نیست؛ ستون‌ها: تاریخ شمسی، مرجع، شرح، بدهکار، بستانکار و مانده اختیاری.",ct);
                decimal? balance=null;if(p.Length>5&&!string.IsNullOrWhiteSpace(p[5])){if(!decimal.TryParse(p[5],NumberStyles.Number,CultureInfo.InvariantCulture,out var b))return await InvalidAsync("مانده ردیف "+number+" معتبر نیست.",ct);balance=b;}
                parsed.Add(new FinanceBankStatementLine{CompanyId=c,LineNumber=parsed.Count+1,TransactionDate=date,ExternalReference=p[1].Trim(),Description=p[2].Trim(),Debit=debit,Credit=credit,RunningBalance=balance});
                if(parsed.Count>20000)return await InvalidAsync("تعداد ردیف‌ها بیش از سقف ۲۰٬۰۰۰ است.",ct);
            }
        }
        catch(MalformedLineException){return await InvalidAsync("ساختار نقل‌قول‌ها در فایل CSV معتبر نیست.",ct);}
        if(parsed.Count==0)return await InvalidAsync("صورت‌حساب هیچ ردیف معتبری ندارد.",ct);
        await using var tx=await db.Database.BeginTransactionAsync(ct);
        var s=new FinanceBankStatement{CompanyId=c,BankAccountId=bank.Id,StatementNumber=Statement.StatementNumber,PeriodStart=start,PeriodEnd=end,OpeningBalance=Statement.OpeningBalance,ClosingBalance=Statement.ClosingBalance,Status=FinanceBankStatementStatus.Imported,SourceFileName=Path.GetFileName(StatementCsv.FileName),ImportedByUserId=UserId};
        db.FinanceBankStatements.Add(s);await db.SaveChangesAsync(ct);foreach(var l in parsed){if(l.TransactionDate<start||l.TransactionDate>end)return await InvalidAsync("تاریخ یکی از ردیف‌ها خارج از دوره صورت‌حساب است.",ct);l.StatementId=s.Id;}db.FinanceBankStatementLines.AddRange(parsed);await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);
        TempData["TreasuryNotice"]=$"صورت‌حساب وارد شد؛ {parsed.Count} ردیف برای تطبیق آماده است.";return RedirectToPage();
    }


    public async Task<IActionResult> OnPostMatchStatementLineAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct) || !await CanManageAsync(ct))
            return Forbid();

        var c = CompanyId;
        var line = await db.FinanceBankStatementLines.SingleOrDefaultAsync(
            x => x.CompanyId == c && x.Id == SelectedStatementLineId, ct);
        if (line is null) return NotFound();
        if (line.Status != FinanceBankStatementLineStatus.Unmatched)
            return await InvalidAsync("این ردیف قبلاً تطبیق یافته یا از تطبیق خارج شده است.", ct);

        var statement = await db.FinanceBankStatements.SingleOrDefaultAsync(
            x => x.CompanyId == c && x.Id == line.StatementId, ct);
        if (statement is null) return NotFound();
        var bank = await db.FinanceBankAccounts.SingleOrDefaultAsync(
            x => x.CompanyId == c && x.Id == statement.BankAccountId && x.IsActive, ct);
        if (bank is null) return await InvalidAsync("حساب بانکی فعال صورت‌حساب پیدا نشد.", ct);

        var candidate = await (from journalLine in db.FinanceJournalLines
            join journal in db.FinanceJournals
                on new { journalLine.CompanyId, journalLine.JournalId } equals new { journal.CompanyId, JournalId = journal.Id }
            where journalLine.CompanyId == c && journalLine.Id == SelectedJournalLineId
                && journalLine.AccountId == bank.GeneralLedgerAccountId
                && journal.Status == FinanceJournalStatus.Posted
                && journal.JournalDate >= line.TransactionDate.AddDays(-3)
                && journal.JournalDate <= line.TransactionDate.AddDays(3)
                && journalLine.Debit == line.Credit
                && journalLine.Credit == line.Debit
                && !db.FinanceBankStatementLines.Any(m => m.CompanyId == c
                    && m.Status == FinanceBankStatementLineStatus.Matched
                    && m.JournalLineId == journalLine.Id)
            select new { journal.Id, Line = journalLine }).SingleOrDefaultAsync(ct);

        if (candidate is null)
            return await InvalidAsync("سند انتخاب‌شده با حساب بانکی، مبلغ، جهت گردش یا تاریخ ردیف صورت‌حساب مطابقت ندارد یا قبلاً استفاده شده است.", ct);

        line.Status = FinanceBankStatementLineStatus.Matched;
        line.JournalId = candidate.Id;
        line.JournalLineId = candidate.Line.Id;
        line.MatchedByUserId = UserId;
        line.MatchedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        TempData["TreasuryNotice"] = "ردیف صورت‌حساب با ردیف سند حسابداری قطعی تطبیق داده شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostReconcileAsync(CancellationToken ct)
    {
        if(!await menuPermissions.CanAccessAsync(User,"Finance",ct)||!await CanManageAsync(ct))return Forbid();
        var c=CompanyId;var s=await db.FinanceBankStatements.SingleOrDefaultAsync(x=>x.CompanyId==c&&x.Id==SelectedStatementId,ct);if(s is null)return NotFound();
        var bank=await db.FinanceBankAccounts.SingleOrDefaultAsync(x=>x.CompanyId==c&&x.Id==s.BankAccountId,ct);if(bank is null)return await InvalidAsync("حساب بانکی صورت‌حساب پیدا نشد.",ct);
        var unmatchedCount = await db.FinanceBankStatementLines.CountAsync(
            x => x.CompanyId == c && x.StatementId == s.Id && x.Status == FinanceBankStatementLineStatus.Unmatched, ct);
        if (unmatchedCount > 0)
            return await InvalidAsync($"ابتدا تمام {unmatchedCount} ردیف تطبیق‌نیافته را با اسناد حسابداری تطبیق دهید یا تعیین تکلیف کنید.", ct);

        var movements = await (from line in db.FinanceJournalLines.AsNoTracking()
            join journal in db.FinanceJournals.AsNoTracking()
                on new { line.CompanyId, line.JournalId } equals new { journal.CompanyId, JournalId = journal.Id }
            where line.CompanyId == c && line.AccountId == bank.GeneralLedgerAccountId
                && journal.Status == FinanceJournalStatus.Posted
                && journal.JournalDate >= s.PeriodStart && journal.JournalDate <= s.PeriodEnd
            select new { line.Debit, line.Credit }).ToListAsync(ct);
        var bookBalance = s.OpeningBalance + movements.Sum(x => x.Debit - x.Credit);
        var difference = s.ClosingBalance - bookBalance;
        var number="BR-"+s.Id+"-"+DateTime.UtcNow.ToString("yyyyMMddHHmmss",CultureInfo.InvariantCulture);
        var rec=new FinanceBankReconciliation{CompanyId=c,StatementId=s.Id,ReconciliationNumber=number,Status=FinanceBankReconciliationStatus.Completed,StatementClosingBalance=s.ClosingBalance,BookBalance=bookBalance,Difference=difference,CreatedByUserId=UserId,CompletedAtUtc=DateTime.UtcNow};
        db.FinanceBankReconciliations.Add(rec);s.Status=FinanceBankStatementStatus.Reconciled;await db.SaveChangesAsync(ct);
        TempData["TreasuryNotice"]=$"تطبیق محاسبه شد. مانده دفتر: {bookBalance:N2}؛ اختلاف: {difference:N2}. برای تأیید نهایی، تأییدکننده مستقل لازم است.";return RedirectToPage();
    }

    public async Task<IActionResult> OnPostApproveReconciliationAsync(CancellationToken ct)
    {
        if(!await menuPermissions.CanAccessAsync(User,"Finance",ct)||!await CanManageAsync(ct))return Forbid();
        var c=CompanyId;var r=await db.FinanceBankReconciliations.SingleOrDefaultAsync(x=>x.CompanyId==c&&x.Id==SelectedReconciliationId,ct);if(r is null)return NotFound();
        if(!FinanceApprovalPolicy.IsIndependentApprover(r.CreatedByUserId,UserId)||r.Status!=FinanceBankReconciliationStatus.Completed||r.Difference!=0m)return await InvalidAsync("فقط تأییدکننده مستقل و در صورت صفر بودن اختلاف می‌تواند تطبیق را تأیید کند.",ct);
        r.Status=FinanceBankReconciliationStatus.Approved;r.ApprovedByUserId=UserId;await db.SaveChangesAsync(ct);TempData["TreasuryNotice"]="تطبیق بانکی با اختلاف صفر تأیید شد.";return RedirectToPage();
    }

    private async Task<IActionResult> InvalidAsync(string message,CancellationToken ct){Error=message;await LoadAsync(ct);return Page();}
    internal static List<string[]> ParseCsvRecords(TextReader reader)
    {
        using var parser=new TextFieldParser(reader);
        parser.TextFieldType=FieldType.Delimited;
        parser.SetDelimiters(",");
        parser.HasFieldsEnclosedInQuotes=true;
        parser.TrimWhiteSpace=false;
        var records=new List<string[]>();
        while(!parser.EndOfData) records.Add(parser.ReadFields()??Array.Empty<string>());
        return records;
    }

    private static bool TryJalali(string? value,out DateOnly date)
    {
        date=default;if(string.IsNullOrWhiteSpace(value))return false;
        var s=value.Trim().Replace('-','/').Replace('\\','/').Replace('۰','0').Replace('۱','1').Replace('۲','2').Replace('۳','3').Replace('۴','4').Replace('۵','5').Replace('۶','6').Replace('۷','7').Replace('۸','8').Replace('۹','9').Replace('٠','0').Replace('١','1').Replace('٢','2').Replace('٣','3').Replace('٤','4').Replace('٥','5').Replace('٦','6').Replace('٧','7').Replace('٨','8').Replace('٩','9');
        var p=s.Split('/',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries);if(p.Length!=3||!int.TryParse(p[0],out var y)||!int.TryParse(p[1],out var m)||!int.TryParse(p[2],out var d))return false;
        try{date=DateOnly.FromDateTime(new PersianCalendar().ToDateTime(y,m,d,0,0,0,0));return true;}catch(ArgumentOutOfRangeException){return false;}
    }
}
