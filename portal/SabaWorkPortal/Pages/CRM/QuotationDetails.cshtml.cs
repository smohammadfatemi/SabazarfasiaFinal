using System.Security.Claims;
using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.CRM;

[Authorize]
public sealed class QuotationDetailsModel(PortalDbContext db, IWebHostEnvironment environment) : PageModel
{
    public sealed record LineRow(int Number, string Name, string Code, string Unit, decimal Quantity,
        decimal UnitPrice, decimal Discount, decimal Tax, decimal Fees, decimal Total,
        IReadOnlyList<SpecRow> Specs);
    public sealed record SpecRow(string Label, string Value, string Unit, string Source);
    public sealed record ApprovalRow(string Type, bool Approved, string Actor, string Comments, DateTime Date);
    public sealed record AuditRow(string Action, string? Previous, string? Next, int Revision, string Actor, string Details, DateTime Date);
    public string Number { get; private set; } = "";
    public string Customer { get; private set; } = "";
    public string Subject { get; private set; } = "";
    public string Owner { get; private set; } = "";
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

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    public async Task<IActionResult> OnPostSubmitForApprovalAsync(int id, CancellationToken ct)
    {
        var userId = UserId;
        if (string.IsNullOrWhiteSpace(userId)) return Challenge();
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();
        var quotation = await db.CrmQuotations.Include(x => x.Lines)
            .FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId, ct);
        if (quotation is null) return NotFound();
        var isAdmin = User.IsInRole("CompanyAdmin") || User.IsInRole("SuperAdmin");
        if (!isAdmin && quotation.OwnerUserId != userId && quotation.CreatedByUserId != userId) return Forbid();
        if (quotation.Status != CrmQuotationStatus.Draft) return BadRequest("Only draft quotations can be submitted for approval.");
        if (quotation.Lines.Count == 0) return BadRequest("A quotation must contain at least one line.");
        var now = DateTime.UtcNow;
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        quotation.Status = CrmQuotationStatus.PendingCommercialApproval;
        quotation.UpdatedAtUtc = now;
        db.CrmQuotationAuditEvents.Add(new CrmQuotationAuditEvent {
            CompanyId = companyId, QuotationId = quotation.Id, Action = "SubmittedForCommercialApproval",
            PreviousStatus = CrmQuotationStatus.Draft.ToString(),
            NewStatus = CrmQuotationStatus.PendingCommercialApproval.ToString(),
            RevisionNumber = quotation.RevisionNumber, ActorUserId = userId,
            Details = "Quotation submitted for commercial review.", OccurredAtUtc = now
        });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostCreateRevisionAsync(int id, CancellationToken ct)
    {
        var userId = UserId;
        if (string.IsNullOrWhiteSpace(userId)) return Challenge();
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();
        var admin = User.IsInRole("CompanyAdmin") || User.IsInRole("SuperAdmin");

        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, ct);
        var source = await db.CrmQuotations
            .Include(x => x.Lines).ThenInclude(x => x.TechnicalSpecifications)
            .FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId, ct);
        if (source is null) return NotFound();
        if (!admin && source.OwnerUserId != userId && source.CreatedByUserId != userId) return Forbid();
        if (source.Status is not (CrmQuotationStatus.Approved or CrmQuotationStatus.SentToCustomer
            or CrmQuotationStatus.Rejected or CrmQuotationStatus.Expired))
            return BadRequest("A revision can only be created from an approved, sent, rejected or expired quotation.");
        if (await db.CrmQuotations.AnyAsync(x => x.CompanyId == companyId
            && x.SupersedesQuotationId == source.Id, ct))
            return BadRequest("A newer revision already exists. Open the latest revision to continue.");

        var now = DateTime.UtcNow;
        var previousStatus = source.Status.ToString();
        var previousDocumentNumber = source.DocumentNumber;
        var revision = new CrmQuotation {
            DocumentNumber = "TMP-" + Guid.NewGuid().ToString("N"),
            CompanyId = companyId, PriceRequestId = source.PriceRequestId,
            CustomerId = source.CustomerId, OwnerUserId = source.OwnerUserId,
            CreatedByUserId = userId, IssuedAtUtc = now, ValidUntilUtc = source.ValidUntilUtc,
            ValidityDays = source.ValidityDays, ProductionLeadTimeDays = source.ProductionLeadTimeDays,
            PaymentTerms = source.PaymentTerms, DeliveryTerms = source.DeliveryTerms,
            CommercialNotes = source.CommercialNotes, CurrencyCode = source.CurrencyCode,
            RevisionNumber = checked(source.RevisionNumber + 1), SupersedesQuotationId = source.Id,
            Status = CrmQuotationStatus.Draft, CreatedAtUtc = now, UpdatedAtUtc = now
        };
        foreach (var oldLine in source.Lines.OrderBy(x => x.LineNumber))
        {
            var line = new CrmQuotationLine {
                CompanyId = companyId, LineNumber = oldLine.LineNumber,
                ProductGroup = oldLine.ProductGroup, ProductCodeSnapshot = oldLine.ProductCodeSnapshot,
                ProductNameSnapshot = oldLine.ProductNameSnapshot, Description = oldLine.Description,
                Unit = oldLine.Unit, Quantity = oldLine.Quantity, UnitPrice = oldLine.UnitPrice,
                DiscountAmount = oldLine.DiscountAmount, TaxAmount = oldLine.TaxAmount,
                FeesAmount = oldLine.FeesAmount, LineTotal = oldLine.LineTotal
            };
            foreach (var spec in oldLine.TechnicalSpecifications.OrderBy(x => x.DisplayOrder))
                line.TechnicalSpecifications.Add(new CrmQuotationTechnicalSpec {
                    CompanyId = companyId, DisplayOrder = spec.DisplayOrder,
                    Label = spec.Label, Value = spec.Value, Unit = spec.Unit, SourceNote = spec.SourceNote
                });
            revision.Lines.Add(line);
        }

        source.Status = CrmQuotationStatus.Superseded;
        source.UpdatedAtUtc = now;
        db.CrmQuotations.Add(revision);
        await db.SaveChangesAsync(ct);
        revision.DocumentNumber = $"QT-{companyId:D3}-{now:yyyyMMdd}-{revision.Id:D6}-R{revision.RevisionNumber}";
        db.CrmQuotationAuditEvents.Add(new CrmQuotationAuditEvent {
            CompanyId = companyId, QuotationId = source.Id, Action = "SupersededByRevision",
            PreviousStatus = previousStatus, NewStatus = CrmQuotationStatus.Superseded.ToString(),
            RevisionNumber = source.RevisionNumber, ActorUserId = userId,
            Details = "Superseded by " + revision.DocumentNumber, OccurredAtUtc = now
        });
        db.CrmQuotationAuditEvents.Add(new CrmQuotationAuditEvent {
            CompanyId = companyId, QuotationId = revision.Id, Action = "RevisionCreated",
            PreviousStatus = null, NewStatus = CrmQuotationStatus.Draft.ToString(),
            RevisionNumber = revision.RevisionNumber, ActorUserId = userId,
            Details = "Created from " + previousDocumentNumber, OccurredAtUtc = now
        });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return RedirectToPage(new { id = revision.Id });
    }

    [BindProperty] public string ApprovalComments { get; set; } = "";

    private async Task<IActionResult> RecordApprovalAsync(int id, CrmQuotationApprovalType type,
        CrmQuotationStatus requiredStatus, bool approved, CancellationToken ct)
    {
        var userId = UserId;
        if (string.IsNullOrWhiteSpace(userId)) return Challenge();
        if (!User.IsInRole("CompanyAdmin") && !User.IsInRole("SuperAdmin")) return Forbid();
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();
        ApprovalComments = (ApprovalComments ?? "").Trim();
        if (ApprovalComments.Length > 1000) return BadRequest("Approval comments cannot exceed 1000 characters.");

        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, ct);
        var quotation = await db.CrmQuotations
            .FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId, ct);
        if (quotation is null) return NotFound();
        if (quotation.Status != requiredStatus)
            return BadRequest("The quotation is not waiting for this approval stage.");
        if (await db.CrmQuotationApprovals.AnyAsync(
            x => x.CompanyId == companyId && x.QuotationId == id && x.ApprovalType == type, ct))
            return BadRequest("A decision for this approval stage has already been recorded.");

        if (type == CrmQuotationApprovalType.Finance)
        {
            var commercialApprover = await db.CrmQuotationApprovals.AsNoTracking()
                .Where(x => x.CompanyId == companyId && x.QuotationId == id
                    && x.ApprovalType == CrmQuotationApprovalType.Commercial && x.Approved)
                .Select(x => x.ActorUserId).SingleOrDefaultAsync(ct);
            if (!CrmQuotationApprovalPolicy.CanApproveFinance(userId, commercialApprover))
                return Forbid();
        }

        var now = DateTime.UtcNow;
        db.CrmQuotationApprovals.Add(new CrmQuotationApproval {
            CompanyId = companyId, QuotationId = id, ApprovalType = type,
            Approved = approved, ActorUserId = userId, Comments = ApprovalComments, ActedAtUtc = now
        });
        var next = !approved ? CrmQuotationStatus.Rejected :
            type == CrmQuotationApprovalType.Commercial
                ? CrmQuotationStatus.PendingFinanceApproval
                : CrmQuotationStatus.Approved;
        var previous = quotation.Status;
        quotation.Status = next;
        quotation.UpdatedAtUtc = now;
        db.CrmQuotationAuditEvents.Add(new CrmQuotationAuditEvent {
            CompanyId = companyId, QuotationId = id,
            Action = type + (approved ? "Approved" : "Rejected"),
            PreviousStatus = previous.ToString(), NewStatus = next.ToString(),
            RevisionNumber = quotation.RevisionNumber, ActorUserId = userId,
            Details = ApprovalComments, OccurredAtUtc = now
        });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return RedirectToPage(new { id });
    }

    public Task<IActionResult> OnPostCommercialDecisionAsync(int id, bool approved, CancellationToken ct) =>
        RecordApprovalAsync(id, CrmQuotationApprovalType.Commercial,
            CrmQuotationStatus.PendingCommercialApproval, approved, ct);

    public Task<IActionResult> OnPostFinanceDecisionAsync(int id, bool approved, CancellationToken ct) =>
        RecordApprovalAsync(id, CrmQuotationApprovalType.Finance,
            CrmQuotationStatus.PendingFinanceApproval, approved, ct);

    public async Task<IActionResult> OnGetDownloadDocxAsync(int id, CancellationToken ct)
    {
        var userId = UserId;
        if (string.IsNullOrWhiteSpace(userId)) return Challenge();
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();
        var q = await db.CrmQuotations.AsNoTracking()
            .Include(x => x.Lines).ThenInclude(x => x.TechnicalSpecifications)
            .FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId, ct);
        if (q is null) return NotFound();
        var admin = User.IsInRole("CompanyAdmin") || User.IsInRole("SuperAdmin");
        if (!admin && q.OwnerUserId != userId && q.CreatedByUserId != userId) return Forbid();

        var templatePath = Path.Combine(environment.ContentRootPath, "App_Data",
            "CrmQuotationTemplates", companyId.ToString(), "active-template.docx");
        if (!System.IO.File.Exists(templatePath))
            return RedirectToPage("/CRM/QuotationTemplate");

        var customer = await db.CrmCustomers.AsNoTracking()
            .Where(x => x.Id == q.CustomerId && x.CompanyId == companyId)
            .Select(x => x.Name).FirstOrDefaultAsync(ct) ?? "";
        var subject = await db.CrmPriceRequests.AsNoTracking()
            .Where(x => x.Id == q.PriceRequestId && x.CompanyId == companyId)
            .Select(x => x.Subject).FirstOrDefaultAsync(ct) ?? "";
        var culture = CultureInfo.GetCultureInfo("fa-IR");
        string DateText(DateTime? date) => date.HasValue
            ? date.Value.ToString("yyyy/MM/dd", culture) : "";
        string Amount(decimal value) => value.ToString("N0", culture);
        var fields = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["DocumentNumber"] = q.DocumentNumber,
            ["CustomerName"] = customer,
            ["CustomerSubject"] = subject,
            ["IssueDate"] = DateText(q.IssuedAtUtc),
            ["ValidUntil"] = DateText(q.ValidUntilUtc),
            ["Currency"] = q.CurrencyCode,
            ["Subtotal"] = Amount(q.Subtotal),
            ["DiscountTotal"] = Amount(q.DiscountTotal),
            ["TaxTotal"] = Amount(q.TaxTotal),
            ["FeesTotal"] = Amount(q.FeesTotal),
            ["GrandTotal"] = Amount(q.GrandTotal),
            ["PaymentTerms"] = q.PaymentTerms,
            ["DeliveryTerms"] = q.DeliveryTerms,
            ["CommercialNotes"] = q.CommercialNotes,
            ["ProductionLeadTimeDays"] = q.ProductionLeadTimeDays?.ToString(culture) ?? "",
            ["RevisionNumber"] = q.RevisionNumber.ToString(culture),
            ["Status"] = q.Status.ToString()
        };
        var lines = q.Lines.OrderBy(x => x.LineNumber).Select(x =>
            new SabaWorkPortal.Services.QuotationDocumentLine(x.LineNumber, x.ProductGroup,
                x.ProductCodeSnapshot, x.ProductNameSnapshot, x.Description,
                string.Join("; ", x.TechnicalSpecifications.OrderBy(spec => spec.DisplayOrder)
                    .Select(spec => $"{spec.Label}: {spec.Value} {spec.Unit}".Trim())),
                x.Unit, x.Quantity, x.UnitPrice, x.DiscountAmount, x.TaxAmount, x.FeesAmount, x.LineTotal)).ToList();
        var template = await System.IO.File.ReadAllBytesAsync(templatePath, ct);
        var document = SabaWorkPortal.Services.CrmQuotationDocumentService.Render(template, fields, lines);
        return File(document,
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            q.DocumentNumber + ".docx");
    }

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Challenge();
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();
        var admin = User.IsInRole("CompanyAdmin") || User.IsInRole("SuperAdmin");
        var q = await db.CrmQuotations.AsNoTracking()
            .Include(x => x.Lines).ThenInclude(x => x.TechnicalSpecifications)
            .Include(x => x.Approvals).Include(x => x.AuditEvents)
            .FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId, ct);
        if (q is null) return NotFound();
        if (!admin && q.OwnerUserId != userId && q.CreatedByUserId != userId) return Forbid();

        Customer = await db.CrmCustomers.AsNoTracking()
            .Where(x => x.Id == q.CustomerId && x.CompanyId == companyId).Select(x => x.Name).FirstOrDefaultAsync(ct) ?? "";
        Subject = await db.CrmPriceRequests.AsNoTracking()
            .Where(x => x.Id == q.PriceRequestId && x.CompanyId == companyId).Select(x => x.Subject).FirstOrDefaultAsync(ct) ?? "";
        Number = q.DocumentNumber; Owner = q.OwnerUserId; Currency = q.CurrencyCode;
        PaymentTerms = q.PaymentTerms; DeliveryTerms = q.DeliveryTerms; Notes = q.CommercialNotes;
        Status = q.Status.ToString(); Subtotal = q.Subtotal; Discount = q.DiscountTotal;
        Tax = q.TaxTotal; Fees = q.FeesTotal; Total = q.GrandTotal;
        Issued = q.IssuedAtUtc; ValidUntil = q.ValidUntilUtc; Revision = q.RevisionNumber;
        Lines = q.Lines.OrderBy(x => x.LineNumber).Select(x => new LineRow(x.LineNumber,
            x.ProductNameSnapshot, x.ProductCodeSnapshot, x.Unit, x.Quantity, x.UnitPrice,
            x.DiscountAmount, x.TaxAmount, x.FeesAmount, x.LineTotal,
            x.TechnicalSpecifications.OrderBy(s => s.DisplayOrder).Select(s =>
                new SpecRow(s.Label, s.Value, s.Unit, s.SourceNote)).ToList())).ToList();
        Approvals = q.Approvals.OrderBy(x => x.ActedAtUtc).Select(x =>
            new ApprovalRow(x.ApprovalType.ToString(), x.Approved, x.ActorUserId, x.Comments, x.ActedAtUtc)).ToList();
        History = q.AuditEvents.OrderByDescending(x => x.OccurredAtUtc).Select(x =>
            new AuditRow(x.Action, x.PreviousStatus, x.NewStatus, x.RevisionNumber,
                x.ActorUserId, x.Details, x.OccurredAtUtc)).ToList();
        return Page();
    }
}