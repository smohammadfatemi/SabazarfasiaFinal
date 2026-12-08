using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.CRM;

[Authorize]
public sealed class QuotationDetailsModel(PortalDbContext db) : PageModel
{
    public sealed record LineRow(int Number, string Name, string Code, string Unit, decimal Quantity,
        decimal UnitPrice, decimal Discount, decimal Tax, decimal Fees, decimal Total,
        IReadOnlyList<SpecRow> Specs);
    public sealed record SpecRow(string Label, string Value, string? Unit, string? Source);
    public sealed record ApprovalRow(string Type, bool Approved, string Actor, string Comments, DateTime Date);
    public sealed record AuditRow(string Action, string? Previous, string? Next, int Revision, string Actor, string? Details, DateTime Date);
    public sealed class DraftEditInput
    {
        public string CurrencyCode { get; set; } = "";
        public DateTime? ValidUntilUtc { get; set; }
        public int? ProductionLeadTimeDays { get; set; }
        public string BuyerContact { get; set; } = "";
        public string PaymentTerms { get; set; } = "";
        public string DeliveryTerms { get; set; } = "";
        public string CommercialNotes { get; set; } = "";
        public List<DraftLineInput> Lines { get; set; } = [];
    }

    public sealed class DraftLineInput
    {
        public string Name { get; set; } = "";
        public string ProductGroup { get; set; } = "";
        public string ProductCode { get; set; } = "";
        public string Description { get; set; } = "";
        public string Unit { get; set; } = "";
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal Discount { get; set; }
        public decimal Tax { get; set; }
        public decimal Fees { get; set; }
        public List<DraftSpecificationInput> Specifications { get; set; } = [];
    }

    public sealed class DraftSpecificationInput
    {
        public string Name { get; set; } = "";
        public string Value { get; set; } = "";
        public string? Unit { get; set; }
        public string? SourceNote { get; set; }
    }

    public string Number { get; private set; } = "";
    public string Customer { get; private set; } = "";
    public string Subject { get; private set; } = "";
    public string Owner { get; private set; } = "";
    public string CreatedBy { get; private set; } = "";
    public string Currency { get; private set; } = "";
    public string PaymentTerms { get; private set; } = "";
    public string DeliveryTerms { get; private set; } = "";
    public string Notes { get; private set; } = "";
    public string Status { get; private set; } = "";
    public decimal Subtotal { get; private set; }
    public decimal Discount { get; private set; }
    public decimal Tax { get; private set; }
    public decimal Fees { get; private set; }
    public decimal Total { get; private set; }
    public DateTime Issued { get; private set; }
    public DateTime? ValidUntil { get; private set; }
    public int Revision { get; private set; }
    public IReadOnlyList<LineRow> Lines { get; private set; } = [];
    public IReadOnlyList<ApprovalRow> Approvals { get; private set; } = [];
    public IReadOnlyList<AuditRow> History { get; private set; } = [];
    [BindProperty] public string ApprovalComments { get; set; } = "";
    [BindProperty] public string CustomerResponseNotes { get; set; } = "";
    [BindProperty] public DraftEditInput Edit { get; set; } = new();
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
    private bool IsAdmin => User.IsInRole("CompanyAdmin") || User.IsInRole("SuperAdmin");

    public async Task<IActionResult> OnPostSubmitForApprovalAsync(int id, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();
        var quotation = await db.CrmQuotations.Include(x => x.Lines)
            .FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId, ct);
        if (quotation is null) return NotFound();
        if (!CrmQuotationPolicy.CanView(quotation, UserId, IsAdmin)) return Forbid();
        if (!CrmQuotationPolicy.CanSubmit(quotation, UserId, IsAdmin))
            return BadRequest("Only a draft quotation with at least one line can be submitted.");

        var now = DateTime.UtcNow;
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var previous = quotation.Status;
        CrmQuotationWorkflow.SubmitForApproval(quotation);
        quotation.UpdatedAtUtc = now;
        AddAudit(quotation, UserId, "SubmittedForCommercialApproval", previous, quotation.Status,
            "Quotation submitted for commercial review.", now);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostMarkSentToCustomerAsync(int id, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (!IsAdmin) return Forbid();
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();

        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, ct);
        var quotation = await db.CrmQuotations.FirstOrDefaultAsync(
            x => x.Id == id && x.CompanyId == companyId, ct);
        if (quotation is null) return NotFound();
        if (quotation.Status != CrmQuotationStatus.Approved)
            return BadRequest("Only a finance-approved quotation can be marked as sent to the customer.");

        var now = DateTime.UtcNow;
        var previous = quotation.Status;
        CrmQuotationWorkflow.MarkSentToCustomer(quotation);
        quotation.UpdatedAtUtc = now;
        AddAudit(quotation, UserId, "SentToCustomer", previous, quotation.Status,
            "Quotation formally marked as sent to the customer.", now);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostRecordCustomerResponseAsync(int id, bool accepted, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (!IsAdmin) return Forbid();
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();
        CustomerResponseNotes = (CustomerResponseNotes ?? "").Trim();
        if (CustomerResponseNotes.Length > 1000)
            return BadRequest("Customer response notes cannot exceed 1000 characters.");

        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, ct);
        var quotation = await db.CrmQuotations.FirstOrDefaultAsync(
            x => x.Id == id && x.CompanyId == companyId, ct);
        if (quotation is null) return NotFound();
        if (quotation.Status != CrmQuotationStatus.SentToCustomer)
            return BadRequest("A customer response can only be recorded for a quotation already sent.");

        var now = DateTime.UtcNow;
        var previous = quotation.Status;
        CrmQuotationWorkflow.RecordCustomerResponse(quotation, accepted);
        quotation.UpdatedAtUtc = now;
        AddAudit(quotation, UserId, accepted ? "CustomerAccepted" : "CustomerRejected",
            previous, quotation.Status, CustomerResponseNotes, now);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostCreateRevisionAsync(int id, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();
        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, ct);
        var source = await db.CrmQuotations
            .Include(x => x.Lines).ThenInclude(x => x.TechnicalSpecifications)
            .FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId, ct);
        if (source is null) return NotFound();
        if (!CrmQuotationPolicy.CanCreateRevision(source, UserId, IsAdmin))
        {
            if (!CrmQuotationPolicy.CanView(source, UserId, IsAdmin)) return Forbid();
            return BadRequest("A revision can only be created from a finalized quotation.");
        }
        if (await db.CrmQuotations.AnyAsync(x => x.CompanyId == companyId && x.SupersedesQuotationId == source.Id, ct))
            return BadRequest("A newer revision already exists. Open the latest revision to continue.");

        var now = DateTime.UtcNow;
        var oldStatus = source.Status;
        var oldNumber = source.DocumentNumber;
        var revision = new CrmQuotation
        {
            DocumentNumber = "TMP-" + Guid.NewGuid().ToString("N"),
            CompanyId = companyId,
            PriceRequestId = source.PriceRequestId,
            CustomerId = source.CustomerId,
            OwnerUserId = source.OwnerUserId,
            CreatedByUserId = UserId,
            CurrencyCode = source.CurrencyCode,
            BuyerContact = source.BuyerContact,
            IssueDateUtc = now,
            ValidUntilUtc = source.ValidUntilUtc,
            ProductionLeadTimeDays = source.ProductionLeadTimeDays,
            PaymentTerms = source.PaymentTerms,
            DeliveryTerms = source.DeliveryTerms,
            CommercialNotes = source.CommercialNotes,
            RevisionNumber = checked(source.RevisionNumber + 1),
            SupersedesQuotationId = source.Id,
            Status = CrmQuotationStatus.Draft,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        foreach (var oldLine in source.Lines.OrderBy(x => x.LineNumber))
        {
            var line = new CrmQuotationLine
            {
                CompanyId = companyId,
                LineNumber = oldLine.LineNumber,
                ProductGroup = oldLine.ProductGroup,
                ProductCode = oldLine.ProductCode,
                ProductNameSnapshot = oldLine.ProductNameSnapshot,
                Description = oldLine.Description,
                Unit = oldLine.Unit,
                Quantity = oldLine.Quantity,
                UnitPrice = oldLine.UnitPrice,
                DiscountAmount = oldLine.DiscountAmount,
                TaxAmount = oldLine.TaxAmount,
                FeesAmount = oldLine.FeesAmount,
                LineTotal = oldLine.LineTotal
            };
            foreach (var spec in oldLine.TechnicalSpecifications.OrderBy(x => x.DisplayOrder))
                line.TechnicalSpecifications.Add(new CrmQuotationTechnicalSpecification
                {
                    CompanyId = companyId,
                    DisplayOrder = spec.DisplayOrder,
                    Name = spec.Name,
                    Value = spec.Value,
                    Unit = spec.Unit,
                    SourceNote = spec.SourceNote
                });
            revision.Lines.Add(line);
        }

        // Revisions copy line inputs, but financial aggregates are not copied from the source.
        // Recalculate them before persisting so the new revision remains financially consistent.
        CrmQuotationCalculator.Recalculate(revision);

        source.Status = CrmQuotationStatus.Superseded;
        source.UpdatedAtUtc = now;
        db.CrmQuotations.Add(revision);
        await db.SaveChangesAsync(ct);
        revision.DocumentNumber = $"QT-{companyId:D3}-{now:yyyyMMdd}-{revision.Id:D6}-R{revision.RevisionNumber}";
        AddAudit(source, UserId, "SupersededByRevision", oldStatus, source.Status,
            "Superseded by " + revision.DocumentNumber, now);
        AddAudit(revision, UserId, "RevisionCreated", null, revision.Status,
            "Created from " + oldNumber, now);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return RedirectToPage(new { id = revision.Id });
    }

    private async Task<IActionResult> RecordApprovalAsync(int id, CrmQuotationApprovalType type,
        bool approved, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (!IsAdmin) return Forbid();
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();
        ApprovalComments = (ApprovalComments ?? "").Trim();
        if (ApprovalComments.Length > 1000) return BadRequest("Approval comments cannot exceed 1000 characters.");

        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, ct);
        var quotation = await db.CrmQuotations.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId, ct);
        if (quotation is null) return NotFound();
        var approvals = await db.CrmQuotationApprovals.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.QuotationId == id).ToListAsync(ct);
        if (!CrmQuotationPolicy.CanApprove(quotation, UserId, IsAdmin, type, approvals))
            return BadRequest("The quotation is not eligible for this approval decision.");

        var now = DateTime.UtcNow;
        var previous = quotation.Status;
        var decision = approved ? CrmQuotationApprovalDecision.Approved : CrmQuotationApprovalDecision.Rejected;
        CrmQuotationWorkflow.RecordDecision(quotation, type, decision);
        quotation.UpdatedAtUtc = now;
        db.CrmQuotationApprovals.Add(new CrmQuotationApproval
        {
            CompanyId = companyId,
            QuotationId = quotation.Id,
            ApprovalType = type,
            Decision = decision,
            ActorUserId = UserId,
            Comment = ApprovalComments,
            OccurredAtUtc = now
        });
        AddAudit(quotation, UserId, type + (approved ? "Approved" : "Rejected"), previous,
            quotation.Status, ApprovalComments, now);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return RedirectToPage(new { id });
    }

    public Task<IActionResult> OnPostCommercialDecisionAsync(int id, bool approved, CancellationToken ct) =>
        RecordApprovalAsync(id, CrmQuotationApprovalType.Commercial, approved, ct);

    public Task<IActionResult> OnPostFinanceDecisionAsync(int id, bool approved, CancellationToken ct) =>
        RecordApprovalAsync(id, CrmQuotationApprovalType.Finance, approved, ct);

    public async Task<IActionResult> OnPostUpdateDraftAsync(int id, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();
        if (Edit is null) return BadRequest("Draft quotation data is required.");

        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, ct);
        var quotation = await db.CrmQuotations
            .Include(x => x.Lines).ThenInclude(x => x.TechnicalSpecifications)
            .Include(x => x.Approvals).Include(x => x.AuditEvents)
            .FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId, ct);
        if (quotation is null) return NotFound();
        if (!CrmQuotationPolicy.CanEditDraft(quotation, UserId, IsAdmin))
        {
            if (!CrmQuotationPolicy.CanView(quotation, UserId, IsAdmin)) return Forbid();
            return BadRequest("Only draft quotations can be edited.");
        }

        Edit.CurrencyCode = (Edit.CurrencyCode ?? "").Trim().ToUpperInvariant();
        Edit.BuyerContact = (Edit.BuyerContact ?? "").Trim();
        Edit.PaymentTerms = (Edit.PaymentTerms ?? "").Trim();
        Edit.DeliveryTerms = (Edit.DeliveryTerms ?? "").Trim();
        Edit.CommercialNotes = (Edit.CommercialNotes ?? "").Trim();
        if (!System.Text.RegularExpressions.Regex.IsMatch(Edit.CurrencyCode, "^[A-Z]{3}$"))
            ModelState.AddModelError(nameof(Edit.CurrencyCode), "Currency must be a three-letter code.");
        if (Edit.Lines is null || Edit.Lines.Count is < 1 or > 100)
            ModelState.AddModelError(nameof(Edit.Lines), "A quotation must contain between 1 and 100 lines.");
        if (Edit.ValidUntilUtc is { } validUntil && validUntil.Year is < 2000 or > 9999 ||
            Edit.ProductionLeadTimeDays is < 0 or > 3650 ||
            Edit.BuyerContact.Length > 160 || Edit.PaymentTerms.Length > 500 ||
            Edit.DeliveryTerms.Length > 500 || Edit.CommercialNotes.Length > 4000)
            ModelState.AddModelError(nameof(Edit), "One or more quotation fields are outside the allowed range.");

        var lines = Edit.Lines ?? [];
        foreach (var line in lines)
        {
            line.Name = (line.Name ?? "").Trim();
            line.ProductGroup = (line.ProductGroup ?? "").Trim();
            line.ProductCode = (line.ProductCode ?? "").Trim();
            line.Description = (line.Description ?? "").Trim();
            line.Unit = (line.Unit ?? "").Trim();
            if (line.Name.Length is < 1 or > 200 || line.ProductGroup.Length > 100 ||
                line.ProductCode.Length > 100 || line.Description.Length > 2000 ||
                line.Unit.Length is < 1 or > 40 || line.Specifications is null ||
                line.Specifications.Count > 50)
                ModelState.AddModelError(nameof(Edit.Lines), "A line or its technical specifications are invalid.");
            foreach (var spec in line.Specifications ?? [])
            {
                spec.Name = (spec.Name ?? "").Trim();
                spec.Value = (spec.Value ?? "").Trim();
                spec.Unit = (spec.Unit ?? "").Trim();
                spec.SourceNote = (spec.SourceNote ?? "").Trim();
                if (spec.Name.Length is < 1 or > 120 || spec.Value.Length is < 1 or > 500 ||
                    spec.Unit.Length > 40 || spec.SourceNote.Length > 500)
                    ModelState.AddModelError(nameof(Edit.Lines), "A technical specification is invalid.");
            }
        }

        var candidate = new CrmQuotation { CurrencyCode = Edit.CurrencyCode };
        for (var index = 0; index < lines.Count; index++)
        {
            var input = lines[index];
            candidate.Lines.Add(new CrmQuotationLine
            {
                LineNumber = index + 1,
                Quantity = input.Quantity,
                UnitPrice = input.UnitPrice,
                DiscountAmount = input.Discount,
                TaxAmount = input.Tax,
                FeesAmount = input.Fees
            });
        }
        if (ModelState.IsValid)
        {
            try
            {
                CrmQuotationCalculator.Recalculate(candidate);
            }
            catch (InvalidOperationException exception)
            {
                ModelState.AddModelError(nameof(Edit.Lines), exception.Message);
            }
        }
        if (!ModelState.IsValid)
        {
            await PopulateAsync(quotation, companyId, ct, populateEditor: false);
            return Page();
        }

        var previousStatus = quotation.Status;
        var existingLines = quotation.Lines.ToList();
        db.CrmQuotationTechnicalSpecifications.RemoveRange(
            existingLines.SelectMany(line => line.TechnicalSpecifications));
        db.CrmQuotationLines.RemoveRange(existingLines);
        quotation.Lines.Clear();
        quotation.CurrencyCode = Edit.CurrencyCode;
        quotation.BuyerContact = Edit.BuyerContact;
        quotation.ValidUntilUtc = Edit.ValidUntilUtc is { } date
            ? DateTime.SpecifyKind(date.Date, DateTimeKind.Utc)
            : null;
        quotation.ProductionLeadTimeDays = Edit.ProductionLeadTimeDays;
        quotation.PaymentTerms = Edit.PaymentTerms;
        quotation.DeliveryTerms = Edit.DeliveryTerms;
        quotation.CommercialNotes = Edit.CommercialNotes;
        for (var index = 0; index < lines.Count; index++)
        {
            var input = lines[index];
            var line = new CrmQuotationLine
            {
                CompanyId = companyId,
                QuotationId = quotation.Id,
                LineNumber = index + 1,
                ProductGroup = input.ProductGroup,
                ProductCode = string.IsNullOrWhiteSpace(input.ProductCode) ? null : input.ProductCode,
                ProductNameSnapshot = input.Name,
                Description = input.Description,
                Unit = input.Unit,
                Quantity = input.Quantity,
                UnitPrice = input.UnitPrice,
                DiscountAmount = input.Discount,
                TaxAmount = input.Tax,
                FeesAmount = input.Fees
            };
            foreach (var spec in input.Specifications)
                line.TechnicalSpecifications.Add(new CrmQuotationTechnicalSpecification
                {
                    CompanyId = companyId,
                    QuotationId = quotation.Id,
                    DisplayOrder = line.TechnicalSpecifications.Count + 1,
                    Name = spec.Name,
                    Value = spec.Value,
                    Unit = spec.Unit,
                    SourceNote = spec.SourceNote
                });
            quotation.Lines.Add(line);
        }
        CrmQuotationCalculator.Recalculate(quotation);
        var now = DateTime.UtcNow;
        quotation.UpdatedAtUtc = now;
        AddAudit(quotation, UserId, "DraftUpdated", previousStatus, quotation.Status,
            "Draft quotation details and line items updated.", now);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnGetDownloadDocxAsync(int id, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();
        var quotation = await db.CrmQuotations.AsNoTracking()
            .Include(x => x.Lines).ThenInclude(x => x.TechnicalSpecifications)
            .FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId, ct);
        if (quotation is null) return NotFound();
        if (!CrmQuotationPolicy.CanView(quotation, UserId, IsAdmin)) return Forbid();

        var templatePath = TemplatePath(companyId);
        EnsureSafeTemplatePath(companyId);
        if (!System.IO.File.Exists(templatePath)) return RedirectToPage("/CRM/QuotationTemplate");
        var customer = await db.CrmCustomers.AsNoTracking()
            .Where(x => x.Id == quotation.CustomerId && x.CompanyId == companyId)
            .Select(x => x.Name).FirstOrDefaultAsync(ct) ?? "";
        var subject = quotation.PriceRequestId.HasValue
            ? await db.CrmPriceRequests.AsNoTracking()
                .Where(x => x.Id == quotation.PriceRequestId.Value && x.CompanyId == companyId)
                .Select(x => x.Subject).FirstOrDefaultAsync(ct) ?? ""
            : "";
        var culture = CultureInfo.GetCultureInfo("fa-IR");
        string DateText(DateTime? date) => date.HasValue ? date.Value.ToString("yyyy/MM/dd", culture) : "";
        string Amount(decimal value) => value.ToString("N2", culture);
        var profile = await CompanyDocumentProfileStore.LoadAsync(companyId, ct);
        var fields = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["SellerName"] = profile.SellerName,
            ["SellerAddress"] = profile.SellerAddress,
            ["SellerPhone"] = profile.SellerPhone,
            ["SellerEmail"] = profile.SellerEmail,
            ["SellerWebsite"] = profile.SellerWebsite,
            ["SellerBankName"] = profile.BankName,
            ["BankName"] = profile.BankName,
            ["SellerAccountHolder"] = profile.AccountHolder,
            ["AccountHolder"] = profile.AccountHolder,
            ["SellerBankAccount"] = profile.BankAccount,
            ["BankAccount"] = profile.BankAccount,
            ["PlaceOfSigning"] = profile.PlaceOfSigning,
            ["ExecutionDate"] = DateText(quotation.IssueDateUtc),
            ["AcceptanceTerms"] = profile.AcceptanceTerms,
            ["GrandTotalWords"] = CrmQuotationDocumentService.AmountInPersianWords(quotation.GrandTotal, quotation.CurrencyCode),
            ["DocumentNumber"] = quotation.DocumentNumber,
            // Legacy Word DOCPROPERTY aliases used by the supplied company templates.
            ["Number"] = quotation.DocumentNumber,
            ["InvoiceDatePersianReverse"] = DateText(quotation.IssueDateUtc),
            ["TotalValueCommaInt"] = Amount(quotation.Subtotal),
            ["TotalValueInt"] = Amount(quotation.Subtotal),
            ["DiscountCommaInt"] = Amount(quotation.DiscountTotal),
            ["DiscountInt"] = Amount(quotation.DiscountTotal),
            ["VatComma"] = Amount(quotation.TaxTotal),
            ["FinalValueComma"] = Amount(quotation.GrandTotal),
            ["FinalValueLetter"] = CrmQuotationDocumentService.AmountInPersianWords(quotation.GrandTotal, quotation.CurrencyCode),
            ["CrmProperty32"] = quotation.ProductionLeadTimeDays?.ToString(culture) ?? "",
            ["CrmProperty34"] = quotation.PaymentTerms,
            ["CrmProperty33"] = quotation.ValidUntilUtc is { } expiry ? expiry.ToString("yyyy/MM/dd", culture) : "",
            ["CustomerName"] = customer,
            ["CustomerSubject"] = subject,
            ["BuyerContact"] = quotation.BuyerContact,
            ["IssueDate"] = DateText(quotation.IssueDateUtc),
            ["ValidUntil"] = DateText(quotation.ValidUntilUtc),
            ["Currency"] = quotation.CurrencyCode,
            ["Subtotal"] = Amount(quotation.Subtotal),
            ["DiscountTotal"] = Amount(quotation.DiscountTotal),
            ["TaxTotal"] = Amount(quotation.TaxTotal),
            ["FeesTotal"] = Amount(quotation.FeesTotal),
            ["GrandTotal"] = Amount(quotation.GrandTotal),
            ["PaymentTerms"] = quotation.PaymentTerms,
            ["DeliveryTerms"] = quotation.DeliveryTerms,
            ["CommercialNotes"] = quotation.CommercialNotes,
            ["ProductionLeadTimeDays"] = quotation.ProductionLeadTimeDays?.ToString(culture) ?? "",
            ["RevisionNumber"] = quotation.RevisionNumber.ToString(culture),
            ["Status"] = quotation.Status.ToString()
        };
        var lines = quotation.Lines.OrderBy(x => x.LineNumber).Select(x =>
            new QuotationDocumentLine(x.LineNumber, x.ProductGroup, x.ProductCode ?? "",
                x.ProductNameSnapshot, x.Description,
                string.Join("; ", x.TechnicalSpecifications.OrderBy(spec => spec.DisplayOrder)
                    .Select(spec => $"{spec.Name}: {spec.Value} {spec.Unit}".Trim())),
                x.Unit, x.Quantity, x.UnitPrice, x.DiscountAmount, x.TaxAmount, x.FeesAmount, x.LineTotal,
                x.TechnicalSpecifications.OrderBy(spec => spec.DisplayOrder)
                    .Select(spec => $"{spec.Value} {spec.Unit}".Trim()).ToList())).ToList();
        var template = await System.IO.File.ReadAllBytesAsync(templatePath, ct);
        var document = CrmQuotationDocumentService.Render(template, fields, lines);
        return File(document, "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            quotation.DocumentNumber + ".docx");
    }

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();
        var quotation = await db.CrmQuotations.AsNoTracking()
            .Include(x => x.Lines).ThenInclude(x => x.TechnicalSpecifications)
            .Include(x => x.Approvals).Include(x => x.AuditEvents)
            .FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId, ct);
        if (quotation is null) return NotFound();
        if (!CrmQuotationPolicy.CanView(quotation, UserId, IsAdmin)) return Forbid();

        await PopulateAsync(quotation, companyId, ct);
        return Page();
    }

    private async Task PopulateAsync(CrmQuotation quotation, int companyId, CancellationToken ct,
        bool populateEditor = true)
    {
        Customer = await db.CrmCustomers.AsNoTracking()
            .Where(x => x.Id == quotation.CustomerId && x.CompanyId == companyId)
            .Select(x => x.Name).FirstOrDefaultAsync(ct) ?? "";
        Subject = quotation.PriceRequestId.HasValue
            ? await db.CrmPriceRequests.AsNoTracking()
                .Where(x => x.Id == quotation.PriceRequestId.Value && x.CompanyId == companyId)
                .Select(x => x.Subject).FirstOrDefaultAsync(ct) ?? ""
            : "";
        Number = quotation.DocumentNumber;
        Owner = quotation.OwnerUserId;
        CreatedBy = quotation.CreatedByUserId;
        Currency = quotation.CurrencyCode;
        PaymentTerms = quotation.PaymentTerms;
        DeliveryTerms = quotation.DeliveryTerms;
        Notes = quotation.CommercialNotes;
        Status = quotation.Status.ToString();
        Subtotal = quotation.Subtotal;
        Discount = quotation.DiscountTotal;
        Tax = quotation.TaxTotal;
        Fees = quotation.FeesTotal;
        Total = quotation.GrandTotal;
        Issued = quotation.IssueDateUtc;
        ValidUntil = quotation.ValidUntilUtc;
        Revision = quotation.RevisionNumber;
        Lines = quotation.Lines.OrderBy(x => x.LineNumber).Select(x => new LineRow(x.LineNumber,
            x.ProductNameSnapshot, x.ProductCode ?? "", x.Unit, x.Quantity, x.UnitPrice,
            x.DiscountAmount, x.TaxAmount, x.FeesAmount, x.LineTotal,
            x.TechnicalSpecifications.OrderBy(spec => spec.DisplayOrder).Select(spec =>
                new SpecRow(spec.Name, spec.Value, spec.Unit, spec.SourceNote)).ToList())).ToList();
        Approvals = quotation.Approvals.OrderBy(x => x.OccurredAtUtc).Select(x =>
            new ApprovalRow(x.ApprovalType.ToString(), x.Decision == CrmQuotationApprovalDecision.Approved,
                x.ActorUserId, x.Comment ?? "", x.OccurredAtUtc)).ToList();
        History = quotation.AuditEvents.OrderByDescending(x => x.OccurredAtUtc).Select(x =>
            new AuditRow(x.ActionKey, x.PreviousStatus?.ToString(), x.NewStatus?.ToString(),
                x.RevisionNumber, x.ActorUserId, x.Details, x.OccurredAtUtc)).ToList();
        if (populateEditor)
        {
            Edit = new DraftEditInput
            {
                CurrencyCode = quotation.CurrencyCode,
                ValidUntilUtc = quotation.ValidUntilUtc,
                ProductionLeadTimeDays = quotation.ProductionLeadTimeDays,
                BuyerContact = quotation.BuyerContact,
                PaymentTerms = quotation.PaymentTerms,
                DeliveryTerms = quotation.DeliveryTerms,
                CommercialNotes = quotation.CommercialNotes,
                Lines = quotation.Lines.OrderBy(x => x.LineNumber).Select(line => new DraftLineInput
                {
                    Name = line.ProductNameSnapshot,
                    ProductGroup = line.ProductGroup,
                    ProductCode = line.ProductCode ?? "",
                    Description = line.Description,
                    Unit = line.Unit,
                    Quantity = line.Quantity,
                    UnitPrice = line.UnitPrice,
                    Discount = line.DiscountAmount,
                    Tax = line.TaxAmount,
                    Fees = line.FeesAmount,
                    Specifications = line.TechnicalSpecifications.OrderBy(spec => spec.DisplayOrder)
                        .Select(spec => new DraftSpecificationInput
                        {
                            Name = spec.Name,
                            Value = spec.Value,
                            Unit = spec.Unit,
                            SourceNote = spec.SourceNote
                        }).ToList()
                }).ToList()
            };
        }
    }

    private static void AddAudit(CrmQuotation quotation, string actorUserId, string action,
        CrmQuotationStatus? previous, CrmQuotationStatus? next, string? details, DateTime occurredAtUtc) =>
        quotation.AuditEvents.Add(new CrmQuotationAuditEvent
        {
            CompanyId = quotation.CompanyId,
            QuotationId = quotation.Id,
            ActorUserId = actorUserId,
            ActionKey = action,
            PreviousStatus = previous,
            NewStatus = next,
            RevisionNumber = quotation.RevisionNumber,
            OccurredAtUtc = occurredAtUtc,
            Details = details
        });

    private string TemplateDirectory(int companyId) => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "SabaWorkPortal", "CrmQuotationTemplates", companyId.ToString());

    private string TemplatePath(int companyId) => Path.Combine(TemplateDirectory(companyId), "active-template.docx");

    private void EnsureSafeTemplatePath(int companyId)
    {
        var current = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "SabaWorkPortal");
        EnsureNotReparsePoint(current);
        foreach (var segment in new[] { "CrmQuotationTemplates", companyId.ToString() })
        {
            current = Path.Combine(current, segment);
            if (!Directory.Exists(current)) return;
            EnsureNotReparsePoint(current);
        }
        EnsureNotReparsePoint(TemplatePath(companyId));
    }
    private static void EnsureNotReparsePoint(string path)
    {
        try
        {
            if ((System.IO.File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                throw new IOException("CRM quotation template storage cannot contain symbolic links or reparse points.");
        }
        catch (FileNotFoundException) { }
        catch (DirectoryNotFoundException) { }
    }
}