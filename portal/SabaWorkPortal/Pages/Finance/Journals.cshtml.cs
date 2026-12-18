using System.ComponentModel.DataAnnotations;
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
public sealed class JournalsModel(
    PortalDbContext db,
    ICompanyScope companyScope,
    MenuPermissionService menuPermissions,
    FinanceJournalPostingService postingService) : PageModel
{
    [BindProperty] public JournalInput Input { get; set; } = new();
    [BindProperty(SupportsGet = true)] public int? SelectedJournalId { get; set; }
    [BindProperty(SupportsGet = true)] public bool EditSelected { get; set; }
    [BindProperty] public string? EditRowVersion { get; set; }
    public int? EditingJournalId { get; private set; }
    [BindProperty(SupportsGet = true)] public string? Search { get; set; }
    [BindProperty(SupportsGet = true)] public string? StatusFilter { get; set; }
    [BindProperty(SupportsGet = true)] public DateOnly? FromDate { get; set; }
    [BindProperty(SupportsGet = true)] public DateOnly? ToDate { get; set; }
    [BindProperty(SupportsGet = true)] public int PageNumber { get; set; } = 1;
    public const int PageSize = 50;
    public int TotalJournalCount { get; private set; }
    public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalJournalCount / (double)PageSize));
    public FinanceJournal? SelectedJournal { get; private set; }
    public sealed record JournalDetailLineRow(int LineNumber, string AccountCode, string AccountName, string? Description,
        string CurrencyCode, decimal ExchangeRate, decimal Debit, decimal Credit, int? CostCenterId, int? ProjectId);
    public IReadOnlyList<JournalDetailLineRow> SelectedLines { get; private set; } = [];
    public IReadOnlyList<FinanceJournal> Journals { get; private set; } = [];
    public IReadOnlyList<SelectListItem> PeriodOptions { get; private set; } = [];
    public IReadOnlyList<SelectListItem> AccountOptions { get; private set; } = [];
    public IReadOnlyList<SelectListItem> DetailAccountOptions { get; private set; } = [];
    public IReadOnlyList<SelectListItem> CostCenterOptions { get; private set; } = [];
    public int ImportedDocumentCount { get; private set; }
    public int ImportedLineCount { get; private set; }
    public DateTime? ImportedAtUtc { get; private set; }

    public sealed class JournalInput
    {
        [Required, StringLength(40)] public string Number { get; set; } = "";
        [Required] public DateOnly JournalDate { get; set; } = PersianFiscalCalendar.Today(DateTime.UtcNow);
        [Range(1, int.MaxValue)] public int FiscalPeriodId { get; set; }
        [Required, StringLength(500)] public string Description { get; set; } = "";
        public List<JournalLineInput> Lines { get; set; } = [new(), new(), new(), new()];
    }

    public sealed class JournalLineInput : IValidatableObject
    {
        public int AccountId { get; set; }
        public int? DetailAccountId { get; set; }
        [StringLength(500)] public string? Description { get; set; }
        [StringLength(3, MinimumLength = 3)] public string CurrencyCode { get; set; } = "IRR";
        public decimal ExchangeRate { get; set; } = 1m;
        public decimal ForeignDebit { get; set; }
        public decimal ForeignCredit { get; set; }
        public int? CostCenterId { get; set; }
        public int? ProjectId { get; set; }
        [StringLength(200)] public string? CounterpartyName { get; set; }
        [StringLength(80)] public string? CounterpartyCode { get; set; }
        public DateOnly? DueDate { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (ExchangeRate <= 0m || ExchangeRate > 999999999999.99999999m)
                yield return new ValidationResult("نرخ ارز باید بزرگ‌تر از صفر و در محدوده مجاز باشد.", [nameof(ExchangeRate)]);
            if (ForeignDebit < 0m || ForeignDebit > 999999999999999.9999m)
                yield return new ValidationResult("مبلغ بدهکار ارزی خارج از محدوده مجاز است.", [nameof(ForeignDebit)]);
            if (ForeignCredit < 0m || ForeignCredit > 999999999999999.9999m)
                yield return new ValidationResult("مبلغ بستانکار ارزی خارج از محدوده مجاز است.", [nameof(ForeignCredit)]);
        }
    }

    private async Task ValidateDetailSelectionsAsync(int companyId, int fiscalPeriodId, List<JournalLineInput> lines, CancellationToken ct)
    {
        var detailIds = lines.Where(x => x.DetailAccountId.HasValue)
            .Select(x => x.DetailAccountId!.Value).Distinct().ToArray();
        var validDetailIds = await db.FinanceDetailAccounts.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.IsActive && !x.RequiresReview && detailIds.Contains(x.Id))
            .Select(x => x.Id).ToListAsync(ct);
        if (validDetailIds.Count != detailIds.Length)
            ModelState.AddModelError("Input.Lines", "Ø­Ø³Ø§Ø¨ ØªÙØµÛŒÙ„ÛŒ Ø§Ù†ØªØ®Ø§Ø¨â€ŒØ´Ø¯Ù‡ Ù…Ø¹ØªØ¨Ø± ÛŒØ§ ÙØ¹Ø§Ù„ Ù†ÛŒØ³Øª.");

        var accountIds = lines.Select(x => x.AccountId).Distinct().ToArray();
        var mappings = await db.FinanceAccountDetailMappings.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.FiscalPeriodId == fiscalPeriodId
                && accountIds.Contains(x.AccountId))
            .ToListAsync(ct);
        foreach (var line in lines)
        {
            var allowed = mappings.Where(x => x.AccountId == line.AccountId).ToArray();
            if (allowed.Any(x => x.IsRequired) && line.DetailAccountId is null)
                ModelState.AddModelError("Input.Lines", "Ø¨Ø±Ø§ÛŒ Ø§ÛŒÙ† Ø­Ø³Ø§Ø¨ Ø¯Ø± Ø¯ÙˆØ±Ù‡ Ù…Ø§Ù„ÛŒ Ø§Ù†ØªØ®Ø§Ø¨â€ŒØ´Ø¯Ù‡ØŒ Ø«Ø¨Øª ØªÙØµÛŒÙ„ÛŒ Ø§Ù„Ø²Ø§Ù…ÛŒ Ø§Ø³Øª.");
            if (line.DetailAccountId is int detailId)
            {
                var selectedMapping = allowed.SingleOrDefault(x => x.DetailAccountId == detailId);
                if (selectedMapping is null)
                    ModelState.AddModelError("Input.Lines", "تفصیلی انتخاب‌شده برای این حساب و دوره مالی مجاز نیست.");
                else if (selectedMapping.RequiresReview)
                    ModelState.AddModelError("Input.Lines", "نگاشت این تفصیلی نیازمند بازبینی است و برای سند جدید قابل استفاده نیست.");
            }
        }
    }
    private int RequireCompanyId() => companyScope.CompanyId is > 0 and int id
        ? id : throw new InvalidOperationException("ابتدا شرکت فعال را انتخاب کنید.");

    private async Task<bool> CanAccessAsync(CancellationToken ct)
        => await menuPermissions.CanAccessAsync(User, "Finance", ct);

    private async Task LoadListsAsync(int companyId, CancellationToken ct)
    {
        PeriodOptions = await db.FinanceFiscalPeriods.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.Status == FinancePeriodStatus.Open)
            .OrderByDescending(x => x.StartDate)
            .Select(x => new SelectListItem(x.Name + " (" + x.Code + ")", x.Id.ToString()))
            .ToListAsync(ct);

        AccountOptions = await db.FinanceAccounts.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.IsActive && x.IsPosting)
            .OrderBy(x => x.Code)
            .Select(x => new SelectListItem(x.Code + " - " + x.Name, x.Id.ToString()))
            .ToListAsync(ct);

        DetailAccountOptions = await db.FinanceDetailAccounts.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.IsActive && !x.RequiresReview
                && db.FinanceAccountDetailMappings.Any(m => m.CompanyId == companyId
                    && m.DetailAccountId == x.Id && !m.RequiresReview))
            .OrderBy(x => x.Code)
            .Select(x => new SelectListItem(x.Code + " - " + x.Name, x.Id.ToString()))
            .ToListAsync(ct);

        CostCenterOptions = await db.FinanceCostCenters.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.IsActive)
            .OrderBy(x => x.Code)
            .Select(x => new SelectListItem(x.Code + " - " + x.Name, x.Id.ToString()))
            .ToListAsync(ct);

        var journalQuery = db.FinanceJournals.AsNoTracking()
            .Where(x => x.CompanyId == companyId);

        if (!string.IsNullOrWhiteSpace(Search))
        {
            var term = Search.Trim();
            journalQuery = journalQuery.Where(x => x.Number.Contains(term) || x.Description.Contains(term));
        }
        if (!string.IsNullOrWhiteSpace(StatusFilter)
            && Enum.TryParse<FinanceJournalStatus>(StatusFilter, true, out var status)
            && Enum.IsDefined(status))
            journalQuery = journalQuery.Where(x => x.Status == status);
        if (FromDate.HasValue)
            journalQuery = journalQuery.Where(x => x.JournalDate >= FromDate.Value);
        if (ToDate.HasValue)
            journalQuery = journalQuery.Where(x => x.JournalDate <= ToDate.Value);

        TotalJournalCount = await journalQuery.CountAsync(ct);
        PageNumber = Math.Clamp(PageNumber, 1, TotalPages);
        Journals = await journalQuery
            .OrderByDescending(x => x.JournalDate)
            .ThenByDescending(x => x.Id)
            .Skip((PageNumber - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync(ct);
    }

    public async Task<IActionResult> OnGetDetailsAsync(int id, CancellationToken cancellationToken)
    {
        if (id <= 0) return NotFound();
        return await OnGetAsync(cancellationToken, id);
    }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken, int? id = null)
    {
        if (id is > 0) SelectedJournalId = id;
        if (!await CanAccessAsync(cancellationToken)) return Forbid();
        var companyId = RequireCompanyId();
        await LoadListsAsync(companyId, cancellationToken);
        if (SelectedJournalId is > 0)
        {
            SelectedJournal = await db.FinanceJournals.AsNoTracking()
                .SingleOrDefaultAsync(x => x.CompanyId == companyId && x.Id == SelectedJournalId.Value, cancellationToken);
            if (SelectedJournal is null) return NotFound();
            if (EditSelected && SelectedJournal.Status == FinanceJournalStatus.Draft
                && SelectedJournal.CreatedByUserId == User.FindFirstValue(ClaimTypes.NameIdentifier)
                && SelectedJournal.SourceModule != "Tadbir")
            {
                var editLines = await db.FinanceJournalLines.AsNoTracking()
                    .Where(x => x.CompanyId == companyId && x.JournalId == SelectedJournal.Id)
                    .OrderBy(x => x.LineNumber).ToListAsync(cancellationToken);
                Input = new JournalInput
                {
                    Number = SelectedJournal.Number,
                    JournalDate = SelectedJournal.JournalDate,
                    FiscalPeriodId = SelectedJournal.FiscalPeriodId,
                    Description = SelectedJournal.Description,
                    Lines = editLines.Select(x => new JournalLineInput
                    {
                        AccountId = x.AccountId, DetailAccountId = x.DetailAccountId, Description = x.Description,
                        CurrencyCode = x.CurrencyCode, ExchangeRate = x.ExchangeRate,
                        ForeignDebit = x.ForeignDebit, ForeignCredit = x.ForeignCredit,
                        CostCenterId = x.CostCenterId, ProjectId = x.ProjectId,
                        CounterpartyCode = x.CounterpartyCode, CounterpartyName = x.CounterpartyName,
                        DueDate = x.DueDate
                    }).ToList()
                };
                while (Input.Lines.Count < 2) Input.Lines.Add(new JournalLineInput());
                EditingJournalId = SelectedJournal.Id;
                EditRowVersion = Convert.ToBase64String(SelectedJournal.RowVersion);
            }
            SelectedLines = await (
                from line in db.FinanceJournalLines.AsNoTracking()
                join account in db.FinanceAccounts.AsNoTracking()
                    on new { line.CompanyId, AccountId = line.AccountId }
                    equals new { account.CompanyId, AccountId = account.Id }
                where line.CompanyId == companyId && account.CompanyId == companyId
                    && line.JournalId == SelectedJournal.Id
                orderby line.LineNumber
                select new JournalDetailLineRow(line.LineNumber, account.Code, account.Name,
                    line.Description, line.CurrencyCode, line.ExchangeRate, line.Debit, line.Credit,
                    line.CostCenterId, line.ProjectId)).ToListAsync(cancellationToken);
        }

        // Select the newest completed archive batch that actually contains accounting
        // vouchers and voucher lines. Later full-system imports may omit these tables;
        // selecting the newest batch unconditionally hides valid historical journals.
        var importedBatch = await db.FinanceTadbirImportBatches.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.Status == "Completed" && x.IsReadOnlyArchive
                && db.FinanceTadbirImportRows.Any(r => r.CompanyId == companyId
                    && r.BatchId == x.Id && r.SourceTable == "__Transaction__" && r.SourceKey != "0")
                && db.FinanceTadbirImportRows.Any(r => r.CompanyId == companyId
                    && r.BatchId == x.Id && r.SourceTable == "__Article__" && r.ParentSourceKey != "0"))
            .OrderByDescending(x => x.ImportedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);
        if (importedBatch is not null)
        {
            ImportedAtUtc = importedBatch.ImportedAtUtc;
            ImportedDocumentCount = await db.FinanceTadbirImportRows.AsNoTracking()
                .CountAsync(x => x.CompanyId == companyId && x.BatchId == importedBatch.Id
                    && x.SourceTable == "__Transaction__" && x.SourceKey != "0", cancellationToken);
            ImportedLineCount = await db.FinanceTadbirImportRows.AsNoTracking()
                .CountAsync(x => x.CompanyId == companyId && x.BatchId == importedBatch.Id
                    && x.SourceTable == "__Article__" && x.ParentSourceKey != "0", cancellationToken);
        }
        return Page();
    }

    public async Task<IActionResult> OnPostCreateAsync(CancellationToken cancellationToken)
    {
        if (!await CanAccessAsync(cancellationToken)) return Forbid();

        var companyId = RequireCompanyId();
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Forbid();

        Input.Lines ??= [];
        var lines = Input.Lines
            .Where(x => x.AccountId > 0 || x.ForeignDebit > 0m || x.ForeignCredit > 0m)
            .ToList();

        if (lines.Count < 2)
            ModelState.AddModelError("Input.Lines", "سند حسابداری باید حداقل دو ردیف معتبر داشته باشد.");

        var period = await db.FinanceFiscalPeriods.SingleOrDefaultAsync(
            x => x.CompanyId == companyId && x.Id == Input.FiscalPeriodId && x.Status == FinancePeriodStatus.Open,
            cancellationToken);

        if (period is null || Input.JournalDate < period.StartDate || Input.JournalDate > period.EndDate)
            ModelState.AddModelError(nameof(Input.FiscalPeriodId), "تاریخ سند باید داخل یک دوره مالی باز باشد.");

        var journalNumber = Input.Number?.Trim() ?? "";
        if (journalNumber.Length > 0 && await db.FinanceJournals.AnyAsync(
            x => x.CompanyId == companyId && x.Number == journalNumber, cancellationToken))
            ModelState.AddModelError(nameof(Input.Number), "شماره سند در این شرکت قبلاً استفاده شده است.");

        var accountIds = lines.Select(x => x.AccountId).Where(x => x > 0).Distinct().ToArray();
        var validAccountIds = await db.FinanceAccounts
            .Where(x => x.CompanyId == companyId && accountIds.Contains(x.Id) && x.IsActive && x.IsPosting)
            .Select(x => x.Id).ToListAsync(cancellationToken);
        if (validAccountIds.Count != accountIds.Length || lines.Any(x => x.AccountId <= 0))
            ModelState.AddModelError("Input.Lines", "تمام ردیف‌ها باید به حساب ثبت‌پذیر و فعال شرکت متصل باشند.");

        await ValidateDetailSelectionsAsync(companyId, Input.FiscalPeriodId, lines, cancellationToken);

        var costCenterIds = lines.Where(x => x.CostCenterId.HasValue).Select(x => x.CostCenterId!.Value).Distinct().ToArray();
        var validCostCenterIds = await db.FinanceCostCenters
            .Where(x => x.CompanyId == companyId && costCenterIds.Contains(x.Id) && x.IsActive)
            .Select(x => x.Id).ToListAsync(cancellationToken);
        if (validCostCenterIds.Count != costCenterIds.Length)
            ModelState.AddModelError("Input.Lines", "مرکز هزینه انتخاب‌شده معتبر یا فعال نیست.");

        var projectIds = lines.Where(x => x.ProjectId.HasValue).Select(x => x.ProjectId!.Value).Distinct().ToArray();
        var validProjectIds = await db.Projects
            .Where(x => x.CompanyId == companyId && projectIds.Contains(x.Id))
            .Select(x => x.Id).ToListAsync(cancellationToken);
        if (validProjectIds.Count != projectIds.Length)
            ModelState.AddModelError("Input.Lines", "پروژه انتخاب‌شده به شرکت فعال تعلق ندارد.");

        var foreignCurrencies = lines
            .Select(x => (x.CurrencyCode ?? "").Trim().ToUpperInvariant())
            .Where(x => x.Length == 3 && x != "IRR")
            .Distinct()
            .ToArray();
        var approvedRateRows = await db.FinanceExchangeRates.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.IsApproved
                && foreignCurrencies.Contains(x.CurrencyCode) && x.EffectiveDate <= Input.JournalDate)
            .OrderBy(x => x.CurrencyCode)
            .ThenByDescending(x => x.EffectiveDate)
            .ToListAsync(cancellationToken);
        var approvedRates = approvedRateRows
            .GroupBy(x => x.CurrencyCode, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(x => x.Key, x => x.First().RateToBase, StringComparer.OrdinalIgnoreCase);
        decimal totalDebit = 0m;
        decimal totalCredit = 0m;
        foreach (var line in lines)
        {
            var currency = (line.CurrencyCode ?? "").Trim().ToUpperInvariant();
            if (currency.Length != 3 || line.ExchangeRate <= 0m
                || line.ForeignDebit < 0m || line.ForeignCredit < 0m
                || (line.ForeignDebit > 0m && line.ForeignCredit > 0m)
                || (line.ForeignDebit == 0m && line.ForeignCredit == 0m))
            {
                ModelState.AddModelError("Input.Lines", "هر ردیف باید فقط یک طرف بدهکار یا بستانکار و نرخ ارز معتبر داشته باشد.");
                continue;
            }

            if (currency == "IRR" && line.ExchangeRate != 1m)
                ModelState.AddModelError("Input.Lines", "نرخ ارز برای ردیف ریالی باید یک باشد.");
            if (currency != "IRR" && (!approvedRates.TryGetValue(currency, out var approvedRate) || approvedRate != line.ExchangeRate))
                ModelState.AddModelError("Input.Lines", $"برای ارز {currency} در تاریخ سند، نرخ مصوب معتبر ثبت نشده یا با نرخ واردشده مطابقت ندارد.");

            totalDebit += decimal.Round(line.ForeignDebit * line.ExchangeRate, 4, MidpointRounding.AwayFromZero);
            totalCredit += decimal.Round(line.ForeignCredit * line.ExchangeRate, 4, MidpointRounding.AwayFromZero);
        }

        totalDebit = decimal.Round(totalDebit, 4, MidpointRounding.AwayFromZero);
        totalCredit = decimal.Round(totalCredit, 4, MidpointRounding.AwayFromZero);
        if (totalDebit <= 0m || totalDebit != totalCredit)
            ModelState.AddModelError("Input.Lines", "جمع بدهکار و بستانکار سند باید برابر و بزرگ‌تر از صفر باشد.");

        if (!ModelState.IsValid)
        {
            await LoadListsAsync(companyId, cancellationToken);
            while (Input.Lines.Count < 2) Input.Lines.Add(new JournalLineInput());
            return Page();
        }

        await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);
        var journal = new FinanceJournal
        {
            CompanyId = companyId,
            Number = journalNumber,
            JournalDate = Input.JournalDate,
            FiscalPeriodId = period!.Id,
            Description = Input.Description.Trim(),
            Status = FinanceJournalStatus.Draft,
            CreatedByUserId = userId,
            CreatedAtUtc = DateTime.UtcNow,
            TotalDebit = totalDebit,
            TotalCredit = totalCredit
        };
        db.FinanceJournals.Add(journal);
        await db.SaveChangesAsync(cancellationToken);

        var lineNumber = 0;
        foreach (var line in lines)
        {
            lineNumber++;
            var currency = (line.CurrencyCode ?? "").Trim().ToUpperInvariant();
            var debit = decimal.Round(line.ForeignDebit * line.ExchangeRate, 4, MidpointRounding.AwayFromZero);
            var credit = decimal.Round(line.ForeignCredit * line.ExchangeRate, 4, MidpointRounding.AwayFromZero);
            db.FinanceJournalLines.Add(new FinanceJournalLine
            {
                CompanyId = companyId,
                JournalId = journal.Id,
                LineNumber = lineNumber,
                AccountId = line.AccountId,
                DetailAccountId = line.DetailAccountId,
                Description = string.IsNullOrWhiteSpace(line.Description) ? Input.Description.Trim() : line.Description.Trim(),
                Debit = debit,
                Credit = credit,
                CurrencyCode = currency,
                ExchangeRate = line.ExchangeRate,
                ForeignDebit = line.ForeignDebit,
                ForeignCredit = line.ForeignCredit,
                CostCenterId = line.CostCenterId,
                ProjectId = line.ProjectId,
                CounterpartyCode = string.IsNullOrWhiteSpace(line.CounterpartyCode) ? null : line.CounterpartyCode.Trim(),
                CounterpartyName = string.IsNullOrWhiteSpace(line.CounterpartyName) ? null : line.CounterpartyName.Trim(),
                DueDate = line.DueDate
            });
        }

        db.FinanceAuditEvents.Add(new FinanceAuditEvent
        {
            CompanyId = companyId,
            EntityType = nameof(FinanceJournal),
            EntityId = journal.Id.ToString(),
            ActionKey = "DraftCreated",
            NewValue = $"Number={journal.Number};Lines={lines.Count};Debit={totalDebit};Credit={totalCredit}",
            UserId = userId,
            OccurredAtUtc = DateTime.UtcNow
        });

        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
        TempData["FinanceMessage"] = "سند چندردیفه با موفقیت به‌صورت پیش‌نویس ثبت شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostUpdateAsync(int id, string? rowVersion, CancellationToken cancellationToken)
    {
        if (!await CanAccessAsync(cancellationToken)) return Forbid();

        var companyId = RequireCompanyId();
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Forbid();
        if (string.IsNullOrWhiteSpace(rowVersion)) return BadRequest("نسخه سند برای کنترل هم‌زمانی ارسال نشده است.");
        byte[] expectedVersion;
        try { expectedVersion = Convert.FromBase64String(rowVersion); }
        catch (FormatException) { return BadRequest("نسخه سند معتبر نیست؛ صفحه را تازه‌سازی کنید."); }
        if (expectedVersion.Length != 8) return BadRequest("نسخه سند ناقص است؛ صفحه را تازه‌سازی کنید.");
        var journal = await db.FinanceJournals.SingleOrDefaultAsync(
            x => x.CompanyId == companyId && x.Id == id, cancellationToken);
        if (journal is null) return NotFound();
        if (journal.Status != FinanceJournalStatus.Draft || journal.CreatedByUserId != userId
            || journal.SourceModule == "Tadbir" || journal.ReversalOfJournalId.HasValue)
            return BadRequest("فقط ایجادکننده می‌تواند پیش‌نویس عادی پورتال را ویرایش کند.");
        db.Entry(journal).Property(x => x.RowVersion).OriginalValue = expectedVersion;

        Input.Lines ??= [];
        var lines = Input.Lines
            .Where(x => x.AccountId > 0 || x.ForeignDebit > 0m || x.ForeignCredit > 0m)
            .ToList();

        if (lines.Count < 2)
            ModelState.AddModelError("Input.Lines", "سند حسابداری باید حداقل دو ردیف معتبر داشته باشد.");

        var period = await db.FinanceFiscalPeriods.SingleOrDefaultAsync(
            x => x.CompanyId == companyId && x.Id == Input.FiscalPeriodId && x.Status == FinancePeriodStatus.Open,
            cancellationToken);

        if (period is null || Input.JournalDate < period.StartDate || Input.JournalDate > period.EndDate)
            ModelState.AddModelError(nameof(Input.FiscalPeriodId), "تاریخ سند باید داخل یک دوره مالی باز باشد.");

        var journalNumber = Input.Number?.Trim() ?? "";
        if (journalNumber.Length > 0 && await db.FinanceJournals.AnyAsync(
            x => x.CompanyId == companyId && x.Id != id && x.Number == journalNumber, cancellationToken))
            ModelState.AddModelError(nameof(Input.Number), "شماره سند در این شرکت قبلاً استفاده شده است.");

        var accountIds = lines.Select(x => x.AccountId).Where(x => x > 0).Distinct().ToArray();
        var validAccountIds = await db.FinanceAccounts
            .Where(x => x.CompanyId == companyId && accountIds.Contains(x.Id) && x.IsActive && x.IsPosting)
            .Select(x => x.Id).ToListAsync(cancellationToken);
        if (validAccountIds.Count != accountIds.Length || lines.Any(x => x.AccountId <= 0))
            ModelState.AddModelError("Input.Lines", "تمام ردیف‌ها باید به حساب ثبت‌پذیر و فعال شرکت متصل باشند.");

        await ValidateDetailSelectionsAsync(companyId, Input.FiscalPeriodId, lines, cancellationToken);

        var costCenterIds = lines.Where(x => x.CostCenterId.HasValue).Select(x => x.CostCenterId!.Value).Distinct().ToArray();
        var validCostCenterIds = await db.FinanceCostCenters
            .Where(x => x.CompanyId == companyId && costCenterIds.Contains(x.Id) && x.IsActive)
            .Select(x => x.Id).ToListAsync(cancellationToken);
        if (validCostCenterIds.Count != costCenterIds.Length)
            ModelState.AddModelError("Input.Lines", "مرکز هزینه انتخاب‌شده معتبر یا فعال نیست.");

        var projectIds = lines.Where(x => x.ProjectId.HasValue).Select(x => x.ProjectId!.Value).Distinct().ToArray();
        var validProjectIds = await db.Projects
            .Where(x => x.CompanyId == companyId && projectIds.Contains(x.Id))
            .Select(x => x.Id).ToListAsync(cancellationToken);
        if (validProjectIds.Count != projectIds.Length)
            ModelState.AddModelError("Input.Lines", "پروژه انتخاب‌شده به شرکت فعال تعلق ندارد.");

        var foreignCurrencies = lines
            .Select(x => (x.CurrencyCode ?? "").Trim().ToUpperInvariant())
            .Where(x => x.Length == 3 && x != "IRR")
            .Distinct()
            .ToArray();
        var approvedRateRows = await db.FinanceExchangeRates.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.IsApproved
                && foreignCurrencies.Contains(x.CurrencyCode) && x.EffectiveDate <= Input.JournalDate)
            .OrderBy(x => x.CurrencyCode)
            .ThenByDescending(x => x.EffectiveDate)
            .ToListAsync(cancellationToken);
        var approvedRates = approvedRateRows
            .GroupBy(x => x.CurrencyCode, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(x => x.Key, x => x.First().RateToBase, StringComparer.OrdinalIgnoreCase);
        decimal totalDebit = 0m;
        decimal totalCredit = 0m;
        foreach (var line in lines)
        {
            var currency = (line.CurrencyCode ?? "").Trim().ToUpperInvariant();
            if (currency.Length != 3 || line.ExchangeRate <= 0m
                || line.ForeignDebit < 0m || line.ForeignCredit < 0m
                || (line.ForeignDebit > 0m && line.ForeignCredit > 0m)
                || (line.ForeignDebit == 0m && line.ForeignCredit == 0m))
            {
                ModelState.AddModelError("Input.Lines", "هر ردیف باید فقط یک طرف بدهکار یا بستانکار و نرخ ارز معتبر داشته باشد.");
                continue;
            }

            if (currency == "IRR" && line.ExchangeRate != 1m)
                ModelState.AddModelError("Input.Lines", "نرخ ارز برای ردیف ریالی باید یک باشد.");
            if (currency != "IRR" && (!approvedRates.TryGetValue(currency, out var approvedRate) || approvedRate != line.ExchangeRate))
                ModelState.AddModelError("Input.Lines", $"برای ارز {currency} در تاریخ سند، نرخ مصوب معتبر ثبت نشده یا با نرخ واردشده مطابقت ندارد.");

            totalDebit += decimal.Round(line.ForeignDebit * line.ExchangeRate, 4, MidpointRounding.AwayFromZero);
            totalCredit += decimal.Round(line.ForeignCredit * line.ExchangeRate, 4, MidpointRounding.AwayFromZero);
        }

        totalDebit = decimal.Round(totalDebit, 4, MidpointRounding.AwayFromZero);
        totalCredit = decimal.Round(totalCredit, 4, MidpointRounding.AwayFromZero);
        if (totalDebit <= 0m || totalDebit != totalCredit)
            ModelState.AddModelError("Input.Lines", "جمع بدهکار و بستانکار سند باید برابر و بزرگ‌تر از صفر باشد.");

        if (!ModelState.IsValid)
        {
            EditingJournalId = id;
            EditRowVersion = rowVersion;
            await LoadListsAsync(companyId, cancellationToken);
            while (Input.Lines.Count < 2) Input.Lines.Add(new JournalLineInput());
            return Page();
        }

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var previous = $"Number={journal.Number};Date={journal.JournalDate};Description={journal.Description};Debit={journal.TotalDebit};Credit={journal.TotalCredit}";
        journal.Number = journalNumber;
        journal.JournalDate = Input.JournalDate;
        journal.FiscalPeriodId = period!.Id;
        journal.Description = Input.Description.Trim();
        journal.TotalDebit = totalDebit;
        journal.TotalCredit = totalCredit;
        var oldLines = await db.FinanceJournalLines
            .Where(x => x.CompanyId == companyId && x.JournalId == journal.Id).ToListAsync(cancellationToken);
        db.FinanceJournalLines.RemoveRange(oldLines);
        var lineNumber = 0;
        foreach (var line in lines)
        {
            lineNumber++;
            var currency = (line.CurrencyCode ?? "").Trim().ToUpperInvariant();
            var debit = decimal.Round(line.ForeignDebit * line.ExchangeRate, 4, MidpointRounding.AwayFromZero);
            var credit = decimal.Round(line.ForeignCredit * line.ExchangeRate, 4, MidpointRounding.AwayFromZero);
            db.FinanceJournalLines.Add(new FinanceJournalLine
            {
                CompanyId = companyId, JournalId = journal.Id, LineNumber = lineNumber,
                AccountId = line.AccountId,
                DetailAccountId = line.DetailAccountId,
                Description = string.IsNullOrWhiteSpace(line.Description) ? Input.Description.Trim() : line.Description.Trim(),
                Debit = debit, Credit = credit, CurrencyCode = currency, ExchangeRate = line.ExchangeRate,
                ForeignDebit = line.ForeignDebit, ForeignCredit = line.ForeignCredit,
                CostCenterId = line.CostCenterId, ProjectId = line.ProjectId,
                CounterpartyCode = string.IsNullOrWhiteSpace(line.CounterpartyCode) ? null : line.CounterpartyCode.Trim(),
                CounterpartyName = string.IsNullOrWhiteSpace(line.CounterpartyName) ? null : line.CounterpartyName.Trim(),
                DueDate = line.DueDate
            });
        }
        db.FinanceAuditEvents.Add(new FinanceAuditEvent
        {
            CompanyId = companyId, EntityType = nameof(FinanceJournal), EntityId = journal.Id.ToString(),
            ActionKey = "DraftUpdated", PreviousValue = previous,
            NewValue = $"Number={journal.Number};Lines={lines.Count};Debit={totalDebit};Credit={totalCredit}",
            UserId = userId, OccurredAtUtc = DateTime.UtcNow
        });
        try { await db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateConcurrencyException)
        {
            await tx.RollbackAsync(cancellationToken);
            TempData["FinanceError"] = "این پیش‌نویس در نشست دیگری تغییر کرده است؛ صفحه با آخرین اطلاعات بارگذاری شد. تغییرات خود را دوباره بررسی کنید.";
            return RedirectToPage();
        }
        await tx.CommitAsync(cancellationToken);
        TempData["FinanceMessage"] = "پیش‌نویس سند با ثبت تغییرات و کنترل نسخه ذخیره شد.";
        return RedirectToPage();
    }


    public async Task<IActionResult> OnPostSubmitAsync(int id, CancellationToken cancellationToken)
    {
        if (!await CanAccessAsync(cancellationToken)) return Forbid();
        var companyId = RequireCompanyId();
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Forbid();

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var journal = await db.FinanceJournals.SingleOrDefaultAsync(
            x => x.CompanyId == companyId && x.Id == id, cancellationToken);
        if (journal is null) return NotFound();
        if (journal.Status != FinanceJournalStatus.Draft || journal.CreatedByUserId != userId)
            return BadRequest("\u0641\u0642\u0637 \u0627\u06CC\u062C\u0627\u062F\u06A9\u0646\u0646\u062F\u0647 \u0645\u06CC\u200C\u062A\u0648\u0627\u0646\u062F \u067E\u06CC\u0634\u200C\u0646\u0648\u06CC\u0633 \u0633\u0646\u062F \u0631\u0627 \u0628\u0631\u0627\u06CC \u062A\u0623\u06CC\u06CC\u062F \u0627\u0631\u0633\u0627\u0644 \u06A9\u0646\u062F.");

        journal.Status = FinanceJournalStatus.Submitted;
        journal.SubmittedByUserId = userId;
        journal.SubmittedAtUtc = DateTime.UtcNow;
        db.FinanceAuditEvents.Add(new FinanceAuditEvent
        {
            CompanyId = companyId, EntityType = nameof(FinanceJournal), EntityId = id.ToString(),
            ActionKey = "Submitted", UserId = userId, OccurredAtUtc = DateTime.UtcNow
        });
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            await tx.RollbackAsync(cancellationToken);
            TempData["FinanceError"] = "\u0648\u0636\u0639\u06CC\u062A \u0633\u0646\u062F \u0647\u0645\u200C\u0632\u0645\u0627\u0646 \u062A\u0648\u0633\u0637 \u06A9\u0627\u0631\u0628\u0631 \u062F\u06CC\u06AF\u0631\u06CC \u062A\u063A\u06CC\u06CC\u0631 \u06A9\u0631\u062F\u0647 \u0627\u0633\u062A\u061B \u0635\u0641\u062D\u0647 \u0631\u0627 \u062A\u0627\u0632\u0647\u200C\u0633\u0627\u0632\u06CC \u0648 \u062F\u0648\u0628\u0627\u0631\u0647 \u0628\u0631\u0631\u0633\u06CC \u06A9\u0646\u06CC\u062F.";
        }
        return RedirectToPage();
    }
    public async Task<IActionResult> OnPostApproveAsync(int id, CancellationToken cancellationToken)
    {
        if (!await CanAccessAsync(cancellationToken)) return Forbid();
        var role = await menuPermissions.GetCurrentRoleAsync(User, cancellationToken);
        if (role is not ("SuperAdmin" or "CompanyAdmin" or "FinanceManager")) return Forbid();

        var companyId = RequireCompanyId();
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Forbid();

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var journal = await db.FinanceJournals.SingleOrDefaultAsync(
            x => x.CompanyId == companyId && x.Id == id, cancellationToken);
        if (journal is null) return NotFound();
        if (journal.Status != FinanceJournalStatus.Submitted || journal.CreatedByUserId == userId)
            return BadRequest("\u062A\u0623\u06CC\u06CC\u062F \u0633\u0646\u062F \u0627\u0631\u0633\u0627\u0644\u06CC \u0641\u0642\u0637 \u062A\u0648\u0633\u0637 \u06A9\u0627\u0631\u0628\u0631 \u062F\u0627\u0631\u0627\u06CC \u0645\u062C\u0648\u0632 \u0645\u0627\u0644\u06CC \u0648 \u063A\u06CC\u0631 \u0627\u0632 \u0627\u06CC\u062C\u0627\u062F\u06A9\u0646\u0646\u062F\u0647 \u0627\u0645\u06A9\u0627\u0646\u200C\u067E\u0630\u06CC\u0631 \u0627\u0633\u062A.");

        journal.Status = FinanceJournalStatus.Approved;
        journal.ApprovedByUserId = userId;
        journal.ApprovedAtUtc = DateTime.UtcNow;
        db.FinanceAuditEvents.Add(new FinanceAuditEvent
        {
            CompanyId = companyId, EntityType = nameof(FinanceJournal), EntityId = id.ToString(),
            ActionKey = "Approved", UserId = userId, OccurredAtUtc = DateTime.UtcNow
        });
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            await tx.RollbackAsync(cancellationToken);
            TempData["FinanceError"] = "\u0648\u0636\u0639\u06CC\u062A \u0633\u0646\u062F \u0647\u0645\u200C\u0632\u0645\u0627\u0646 \u062A\u0648\u0633\u0637 \u06A9\u0627\u0631\u0628\u0631 \u062F\u06CC\u06AF\u0631\u06CC \u062A\u063A\u06CC\u06CC\u0631 \u06A9\u0631\u062F\u0647 \u0627\u0633\u062A\u061B \u0635\u0641\u062D\u0647 \u0631\u0627 \u062A\u0627\u0632\u0647\u200C\u0633\u0627\u0632\u06CC \u0648 \u062F\u0648\u0628\u0627\u0631\u0647 \u0628\u0631\u0631\u0633\u06CC \u06A9\u0646\u06CC\u062F.";
        }
        return RedirectToPage();
    }
    public async Task<IActionResult> OnPostReverseAsync(int id, CancellationToken cancellationToken)
    {
        if (!await CanAccessAsync(cancellationToken)) return Forbid();
        var role = await menuPermissions.GetCurrentRoleAsync(User, cancellationToken);
        if (role is not ("SuperAdmin" or "CompanyAdmin" or "FinanceManager")) return Forbid();
        var companyId = RequireCompanyId(); var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Forbid();
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var original = await db.FinanceJournals.SingleOrDefaultAsync(x => x.CompanyId == companyId && x.Id == id, cancellationToken);
        if (original is null) return NotFound();
        if (original.Status != FinanceJournalStatus.Posted || original.SourceModule == "Tadbir" || original.SourceDocumentType == "FixedAssetDepreciation" || original.ReversalOfJournalId.HasValue) return BadRequest("فقط سند قطعی پورتال قابل برگشت است؛ اسناد آرشیوی تدبیر فقط‌خواندنی‌اند و برگشت استهلاک دارایی باید از گردش اختصاصی دارایی انجام شود.");
        if (await db.FinanceJournals.AnyAsync(x => x.CompanyId == companyId && x.ReversalOfJournalId == original.Id, cancellationToken)) return BadRequest("برای این سند قبلاً سند برگشت ایجاد شده است.");
        var reversalDate = PersianFiscalCalendar.Today(DateTime.UtcNow);
        var period = await db.FinanceFiscalPeriods.SingleOrDefaultAsync(x => x.CompanyId == companyId && x.Status == FinancePeriodStatus.Open && reversalDate >= x.StartDate && reversalDate <= x.EndDate, cancellationToken);
        if (period is null) return BadRequest("برای تاریخ جاری دوره مالی باز وجود ندارد؛ ابتدا دوره مالی معتبر را تعریف یا باز کنید.");
        var originalLines = await db.FinanceJournalLines.Where(x => x.CompanyId == companyId && x.JournalId == original.Id).OrderBy(x => x.LineNumber).ToListAsync(cancellationToken);
        if (originalLines.Count < 2) return BadRequest("سند اصلی ردیف کافی برای برگشت ندارد.");
        var now = DateTime.UtcNow;
        var reversal = new FinanceJournal { CompanyId = companyId, Number = string.Concat("REV-", original.Id, "-", now.ToString("yyyyMMddHHmmss")), JournalDate = reversalDate, FiscalPeriodId = period.Id, Description = string.Concat("برگشت سند ", original.Number, " - ", original.Description), SourceModule = "Finance", SourceDocumentType = "JournalReversal", SourceDocumentId = original.Id.ToString(System.Globalization.CultureInfo.InvariantCulture), ReversalOfJournalId = original.Id, Status = FinanceJournalStatus.Draft, CreatedByUserId = userId, CreatedAtUtc = now, TotalDebit = original.TotalCredit, TotalCredit = original.TotalDebit };
        db.FinanceJournals.Add(reversal); await db.SaveChangesAsync(cancellationToken);
        foreach (var line in originalLines) db.FinanceJournalLines.Add(new FinanceJournalLine { CompanyId = companyId, JournalId = reversal.Id, LineNumber = line.LineNumber, AccountId = line.AccountId, Description = string.Concat("برگشت: ", line.Description), Debit = line.Credit, Credit = line.Debit, CurrencyCode = line.CurrencyCode, ExchangeRate = line.ExchangeRate, ForeignDebit = line.ForeignCredit, ForeignCredit = line.ForeignDebit, CostCenterId = line.CostCenterId, ProjectId = line.ProjectId, DetailAccountId = line.DetailAccountId, CounterpartyCode = line.CounterpartyCode, CounterpartyName = line.CounterpartyName, DueDate = line.DueDate });
        db.FinanceAuditEvents.Add(new FinanceAuditEvent { CompanyId = companyId, EntityType = nameof(FinanceJournal), EntityId = reversal.Id.ToString(), ActionKey = "ReversalDraftCreated", PreviousValue = string.Concat("OriginalJournalId=", original.Id, ";Number=", original.Number), NewValue = string.Concat("ReversalOfJournalId=", original.Id, ";Debit=", reversal.TotalDebit, ";Credit=", reversal.TotalCredit), UserId = userId, OccurredAtUtc = now });
        await db.SaveChangesAsync(cancellationToken); await transaction.CommitAsync(cancellationToken);
        TempData["FinanceMessage"] = string.Concat("پیش‌نویس برگشت سند ", original.Number, " ایجاد شد؛ برای قطعی‌شدن باید گردش تأیید مستقل را طی کند."); return RedirectToPage();
    }
    public async Task<IActionResult> OnPostPostAsync(int id, CancellationToken cancellationToken)
    {
        if (!await CanAccessAsync(cancellationToken)) return Forbid();
        var role = await menuPermissions.GetCurrentRoleAsync(User, cancellationToken);
        if (role is not ("SuperAdmin" or "CompanyAdmin" or "FinanceManager")) return Forbid();
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Forbid();

        await postingService.PostAsync(id, userId, cancellationToken);
        TempData["FinanceMessage"] = "سند پس از کنترل نهایی در دفتر کل قطعی شد.";
        return RedirectToPage();
    }
}
