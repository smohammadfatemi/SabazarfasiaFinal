using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Procurement;

[Authorize]
public sealed class InvoicesModel(PortalDbContext db, FinanceJournalPostingService journalPosting) : PageModel
{
    public sealed class InvoiceLineInput
    {
        public int PurchaseOrderLineId { get; set; }
        public decimal InvoicedQuantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal TaxAmount { get; set; }
    }

    public sealed record OrderOption(int Id, string Number, string Supplier, PurchaseOrderStatus Status, string Currency);
    public sealed record OrderLineOption(int Id, string Description, string Unit, decimal Ordered, decimal Received, decimal UnitPrice, decimal Discount, decimal Tax);
    public sealed record InvoiceRow(int Id, string Number, string OrderNumber, string Supplier, DateTime InvoiceDate, decimal Total, string Currency, SupplierInvoiceStatus Status, string MatchSummary);

    public IReadOnlyList<OrderOption> Orders { get; private set; } = [];
    public IReadOnlyList<OrderLineOption> OrderLines { get; private set; } = [];
    public IReadOnlyList<InvoiceRow> Invoices { get; private set; } = [];
    public int? SelectedOrderId { get; private set; }
    public string? Notice { get; private set; }

    [BindProperty] public int PurchaseOrderId { get; set; }
    [BindProperty] public string SupplierInvoiceNumber { get; set; } = "";
    [BindProperty] public DateTime InvoiceDate { get; set; } = DateTime.Today;
    [BindProperty] public DateTime? DueDate { get; set; }
    [BindProperty] public List<InvoiceLineInput> Lines { get; set; } = [];

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
    private int CompanyId => db.CurrentCompanyId ?? 0;
    private async Task<string?> RoleAsync() => CompanyId <= 0 || UserId.Length == 0 ? null :
        await db.CompanyMemberships.AsNoTracking().Where(x => x.CompanyId == CompanyId && x.UserId == UserId && x.IsActive)
            .Select(x => x.Role).FirstOrDefaultAsync();
    private bool CanManage(string? role) => User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "ProcurementManager" or "FinanceManager";

    public async Task<IActionResult> OnGetAsync(int? orderId)
    {
        if (!CanManage(await RoleAsync())) return Forbid();
        SelectedOrderId = orderId;
        PurchaseOrderId = orderId ?? 0;
        Notice = TempData["SupplierInvoiceNotice"] as string;
        await LoadAsync(orderId);
        return Page();
    }

    public async Task<IActionResult> OnPostRegisterAsync()
    {
        if (!CanManage(await RoleAsync())) return Forbid();
        var number = (SupplierInvoiceNumber ?? "").Trim();
        if (number.Length is < 1 or > 80 || InvoiceDate == default ||
            (DueDate.HasValue && DueDate.Value.Date < InvoiceDate.Date) ||
            Lines is null || Lines.Count is < 1 or > 100)
            return await InvalidAsync("Check supplier invoice number, invoice/due dates and invoice line count.");

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var order = await db.PurchaseOrders.Include(x => x.Lines)
            .SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == PurchaseOrderId);
        if (order is null) return NotFound();
        if (order.Status is not (PurchaseOrderStatus.Issued or PurchaseOrderStatus.PartiallyReceived or PurchaseOrderStatus.Received) ||
            order.Lines.Count == 0)
            return await InvalidAsync("Only an issued purchase order with lines can be invoiced.");
        var supplier = await db.ProcurementSuppliers.AsNoTracking()
            .SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == order.SupplierId);
        if (supplier is null) return await InvalidAsync("Purchase order supplier could not be verified.");
        if (await db.SupplierInvoices.AnyAsync(x => x.CompanyId == CompanyId && x.SupplierId == order.SupplierId && x.SupplierInvoiceNumber == number))
            return await InvalidAsync("This supplier invoice number is already registered for this supplier.");

        var submittedIds = Lines.Where(x => x.InvoicedQuantity > 0m).Select(x => x.PurchaseOrderLineId).ToArray();
        if (submittedIds.Length == 0 || submittedIds.Distinct().Count() != submittedIds.Length ||
            Lines.Any(x => x.InvoicedQuantity < 0m || x.UnitPrice < 0m || x.DiscountAmount < 0m || x.TaxAmount < 0m ||
                           x.InvoicedQuantity > 0m && (x.UnitPrice > 1000000000000m || x.DiscountAmount > 1000000000000m || x.TaxAmount > 1000000000000m)))
            return await InvalidAsync("Invoice quantities and amounts must be non-negative, bounded and contain at least one positive line.");

        var orderLines = order.Lines.ToDictionary(x => x.Id);
        if (submittedIds.Any(x => !orderLines.ContainsKey(x)))
            return await InvalidAsync("An invoice line does not belong to the selected purchase order.");
        var currency = order.Lines.Select(x => x.CurrencyCode).Distinct(StringComparer.OrdinalIgnoreCase).SingleOrDefault();
        if (string.IsNullOrWhiteSpace(currency))
            return await InvalidAsync("A purchase order must use one consistent currency.");
        var now = DateTime.UtcNow;
        var invoice = new SupplierInvoice {
            SupplierId = supplier.Id, PurchaseOrderId = order.Id, SupplierInvoiceNumber = number,
            InvoiceDateUtc = DateTime.SpecifyKind(InvoiceDate.Date, DateTimeKind.Utc),
            DueDateUtc = DueDate.HasValue ? DateTime.SpecifyKind(DueDate.Value.Date, DateTimeKind.Utc) : null,
            CurrencyCode = currency, RecordedByUserId = UserId, RecordedAtUtc = now,
            Status = SupplierInvoiceStatus.Disputed
        };

        var errors = new List<string>();
        decimal subtotal = 0m, discountTotal = 0m, taxTotal = 0m, totalAmount = 0m;
        foreach (var input in Lines.Where(x => x.InvoicedQuantity > 0m))
        {
            if (input.InvoicedQuantity != decimal.Round(input.InvoicedQuantity, 6) ||
                input.UnitPrice != decimal.Round(input.UnitPrice, 6))
                return await InvalidAsync("Invoice quantities and unit prices support up to six decimal places.");
            var poLine = orderLines[input.PurchaseOrderLineId];
            if (poLine.OrderedQuantity <= 0m || input.InvoicedQuantity > poLine.OrderedQuantity)
                return await InvalidAsync($"Invoice quantity exceeds the ordered quantity for line {poLine.Id}.");

            decimal acceptedQuantity;
            if (poLine.InventoryItemId.HasValue)
            {
                acceptedQuantity = await (
                    from receiptLine in db.ProcurementGoodsReceiptLines
                    join lot in db.InventoryLots
                        on new { receiptLine.CompanyId, receiptLine.InventoryItemId, receiptLine.InventoryLotId }
                        equals new { lot.CompanyId, lot.InventoryItemId, InventoryLotId = lot.Id }
                    where receiptLine.CompanyId == CompanyId && receiptLine.PurchaseOrderLineId == poLine.Id &&
                          lot.QualityStatus == InventoryLotQualityStatus.Released
                    select (decimal?)receiptLine.Quantity).SumAsync() ?? 0m;
            }
            else
            {
                acceptedQuantity = await db.ProcurementServiceAcceptances.AnyAsync(x =>
                    x.CompanyId == CompanyId && x.PurchaseOrderLineId == poLine.Id) ? poLine.OrderedQuantity : 0m;
            }

            var previouslyInvoiced = await db.SupplierInvoiceLines.Where(x =>
                    x.CompanyId == CompanyId && x.PurchaseOrderLineId == poLine.Id &&
                    db.SupplierInvoices.Any(h => h.CompanyId == CompanyId && h.Id == x.SupplierInvoiceId &&
                        h.Status != SupplierInvoiceStatus.Rejected))
                .Select(x => (decimal?)x.InvoicedQuantity).SumAsync() ?? 0m;
            var available = Math.Max(0m, acceptedQuantity - previouslyInvoiced);
            if (input.InvoicedQuantity > available)
                errors.Add($"PO line {poLine.Id}: invoice quantity {input.InvoicedQuantity} exceeds quality-released/service-accepted balance {available}.");

            var match = ProcurementInvoiceMatchingRules.Evaluate(poLine, input.InvoicedQuantity, input.UnitPrice,
                input.DiscountAmount, input.TaxAmount, acceptedQuantity, previouslyInvoiced);
            if (!match.IsMatched)
                errors.Add($"PO line {poLine.Id}: {match.Reason}");
            var lineTotal = match.LineTotal;

            invoice.Lines.Add(new SupplierInvoiceLine {
                CompanyId = CompanyId, PurchaseOrderLineId = poLine.Id,
                InvoicedQuantity = input.InvoicedQuantity, UnitPrice = input.UnitPrice,
                DiscountAmount = input.DiscountAmount, TaxAmount = input.TaxAmount, LineTotal = lineTotal
            });
            subtotal += decimal.Round(input.UnitPrice * input.InvoicedQuantity, 2, MidpointRounding.AwayFromZero);
            discountTotal += input.DiscountAmount;
            taxTotal += input.TaxAmount;
            totalAmount += lineTotal;
        }

        invoice.Subtotal = decimal.Round(subtotal, 2, MidpointRounding.AwayFromZero);
        invoice.DiscountTotal = decimal.Round(discountTotal, 2, MidpointRounding.AwayFromZero);
        invoice.TaxTotal = decimal.Round(taxTotal, 2, MidpointRounding.AwayFromZero);
        invoice.TotalAmount = decimal.Round(totalAmount, 2, MidpointRounding.AwayFromZero);
        invoice.Status = errors.Count == 0 ? SupplierInvoiceStatus.Matched : SupplierInvoiceStatus.Disputed;
        invoice.MatchSummary = errors.Count == 0
            ? "All submitted lines match approved PO prices and quantities are within quality-released goods or accepted services."
            : string.Join(" | ", errors).Length > 2000 ? string.Join(" | ", errors)[..2000] : string.Join(" | ", errors);
        invoice.MatchedAtUtc = now;
        db.SupplierInvoices.Add(invoice);
        db.ActivityLogs.Add(new PortalActivityLog {
            UserId = UserId, ActionKey = invoice.Status == SupplierInvoiceStatus.Matched ? "procurement.invoice.matched" : "procurement.invoice.disputed",
            Description = $"Supplier invoice {number} for PO {order.OrderNumber} recorded with status {invoice.Status}; total {invoice.TotalAmount} {currency}.",
            EntityType = nameof(SupplierInvoice), EntityId = number, OccurredAt = now
        });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        TempData["SupplierInvoiceNotice"] = $"Invoice {number} registered. Match status: {invoice.Status}.";
        return RedirectToPage(new { orderId = order.Id });
    }

    public async Task<IActionResult> OnPostApproveAsync(int id, string? approvalComment)
    {
        if (!CanManage(await RoleAsync())) return Forbid();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var invoice = await db.SupplierInvoices.Include(x => x.Lines)
            .SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == id);
        if (invoice is null) return NotFound();
        if (invoice.Status != SupplierInvoiceStatus.Matched || invoice.RecordedByUserId == UserId)
            return await InvalidAsync("Only a matched invoice can be approved by a different authorized reviewer.");
        if (!await IsIndependentReviewerAsync(invoice))
            return await InvalidAsync("Invoice approval requires an independent reviewer who did not create, issue, evaluate, receive or accept the source transaction.");
        if (!await IsInvoiceMatchStillValidAsync(invoice))
            return await InvalidAsync("Source receipt quality or accepted quantity changed after matching. Reject and re-register the corrected supplier invoice before approval.");

        var now = DateTime.UtcNow;
        invoice.Status = SupplierInvoiceStatus.Approved;
        invoice.ApprovedByUserId = UserId;
        invoice.ApprovedAtUtc = now;
        invoice.ApprovalComment = string.IsNullOrWhiteSpace(approvalComment) ? null : approvalComment.Trim()[..Math.Min(approvalComment.Trim().Length, 1000)];

        string? ledgerError;
        try
        {
            ledgerError = await PostInvoiceToLedgerAsync(invoice, now);
        }
        catch (InvalidOperationException ex)
        {
            await tx.RollbackAsync();
            return await InvalidAsync("ثبت حسابداری فاکتور انجام نشد: " + ex.Message);
        }
        if (ledgerError is not null)
        {
            await tx.RollbackAsync();
            return await InvalidAsync(ledgerError);
        }

        db.ActivityLogs.Add(new PortalActivityLog {
            UserId = UserId, ActionKey = "procurement.invoice.approved",
            Description = $"Supplier invoice {invoice.SupplierInvoiceNumber} approved and posted to GL journal {invoice.FinanceJournalId}; total {invoice.TotalAmount} {invoice.CurrencyCode}.",
            EntityType = nameof(SupplierInvoice), EntityId = invoice.Id.ToString(), OccurredAt = now
        });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        TempData["SupplierInvoiceNotice"] = $"فاکتور {invoice.SupplierInvoiceNumber} تأیید و سند دفتر کل آن ثبت شد.";
        return RedirectToPage();
    }

    private async Task<string?> PostInvoiceToLedgerAsync(SupplierInvoice invoice, DateTime now)
    {
        if (invoice.FinanceJournalId.HasValue)
            return "برای این فاکتور قبلاً سند دفتر کل ثبت شده است.";
        if (invoice.Lines.Count == 0 || invoice.TotalAmount <= 0m)
            return "فاکتور بدون ردیف معتبر یا با مبلغ غیرمثبت قابل ثبت حسابداری نیست.";

        var journalDate = DateOnly.FromDateTime(invoice.InvoiceDateUtc);
        var period = await db.FinanceFiscalPeriods.SingleOrDefaultAsync(x =>
            x.CompanyId == CompanyId && x.Status == FinancePeriodStatus.Open
            && x.StartDate <= journalDate && x.EndDate >= journalDate);
        if (period is null)
            return "برای تاریخ فاکتور، دوره مالی باز و معتبر وجود ندارد.";

        var orderLineIds = invoice.Lines.Select(x => x.PurchaseOrderLineId).Distinct().ToArray();
        var orderLines = await db.PurchaseOrderLines.AsNoTracking()
            .Where(x => x.CompanyId == CompanyId && orderLineIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id);
        if (orderLines.Count != orderLineIds.Length)
            return "یک یا چند ردیف فاکتور به ردیف سفارش خرید معتبر متصل نیست.";

        decimal inventoryNet = 0m, serviceNet = 0m, taxTotal = 0m, lineTotal = 0m;
        foreach (var line in invoice.Lines)
        {
            if (!orderLines.TryGetValue(line.PurchaseOrderLineId, out var orderLine)
                || line.LineTotal < 0m || line.TaxAmount < 0m || line.LineTotal < line.TaxAmount)
                return "مبالغ یا ارتباط ردیف‌های فاکتور با سفارش خرید معتبر نیست.";
            var net = line.LineTotal - line.TaxAmount;
            if (orderLine.InventoryItemId.HasValue) inventoryNet += net;
            else serviceNet += net;
            taxTotal += line.TaxAmount;
            lineTotal += line.LineTotal;
        }
        if (decimal.Round(lineTotal, 2, MidpointRounding.AwayFromZero) != invoice.TotalAmount
            || decimal.Round(taxTotal, 2, MidpointRounding.AwayFromZero) != invoice.TaxTotal
            || decimal.Round(inventoryNet + serviceNet + taxTotal, 2, MidpointRounding.AwayFromZero) != invoice.TotalAmount)
            return "جمع ردیف‌ها، مالیات و مبلغ نهایی فاکتور با یکدیگر تطبیق ندارند.";

        async Task<FinanceAccount?> ResolveMappedAccountAsync(FinanceAnalysisRole role)
        {
            var ids = await db.FinanceAccountAnalysisMappings.AsNoTracking()
                .Where(x => x.CompanyId == CompanyId && x.Role == role
                    && x.EffectiveFrom <= journalDate && (!x.EffectiveTo.HasValue || x.EffectiveTo.Value >= journalDate))
                .Select(x => x.AccountId).Distinct().ToListAsync();
            if (ids.Count != 1) return null;
            return await db.FinanceAccounts.SingleOrDefaultAsync(x =>
                x.CompanyId == CompanyId && x.Id == ids[0] && x.IsActive && x.IsPosting);
        }

        var payableAccount = await ResolveMappedAccountAsync(FinanceAnalysisRole.PayablesControl);
        if (payableAccount is null)
            return "برای نقش حساب‌های پرداختنی باید دقیقاً یک حساب کنترل فعال و تاریخ‌معتبر تعریف شده باشد.";
        var inventoryAccount = inventoryNet > 0m ? await ResolveMappedAccountAsync(FinanceAnalysisRole.InventoryControl) : null;
        if (inventoryNet > 0m && inventoryAccount is null)
            return "برای نقش موجودی کالا باید دقیقاً یک حساب فعال و تاریخ‌معتبر تعریف شده باشد.";
        var serviceAccount = serviceNet > 0m ? await ResolveMappedAccountAsync(FinanceAnalysisRole.OperatingExpensesControl) : null;
        if (serviceNet > 0m && serviceAccount is null)
            return "برای هزینه خدمات خریداری‌شده باید نگاشت حساب هزینه‌های عملیاتی تعریف شود.";
        var taxAccount = taxTotal > 0m ? await ResolveMappedAccountAsync(FinanceAnalysisRole.InputTaxControl) : null;
        if (taxTotal > 0m && taxAccount is null)
            return "برای مالیات و عوارض خرید باید نگاشت مستقل حساب مالیات بر ارزش افزوده خرید تعریف شود.";

        var supplier = await db.ProcurementSuppliers.AsNoTracking()
            .SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == invoice.SupplierId);
        if (supplier is null) return "تأمین‌کننده فاکتور در شرکت فعال پیدا نشد.";

        var exchangeRate = 1m;
        if (!string.Equals(invoice.CurrencyCode, "IRR", StringComparison.OrdinalIgnoreCase))
        {
            var rate = await db.FinanceExchangeRates.AsNoTracking()
                .Where(x => x.CompanyId == CompanyId && x.CurrencyCode == invoice.CurrencyCode
                    && x.IsApproved && x.EffectiveDate <= journalDate)
                .OrderByDescending(x => x.EffectiveDate).FirstOrDefaultAsync();
            if (rate is null || rate.RateToBase <= 0m)
                return "برای ارز فاکتور، نرخ تبدیل تأییدشده تا تاریخ سند مالی وجود ندارد.";
            exchangeRate = rate.RateToBase;
        }

        var sourceId = invoice.Id.ToString();
        if (await db.FinanceJournals.AnyAsync(x => x.CompanyId == CompanyId
            && x.SourceModule == "Procurement" && x.SourceDocumentType == nameof(SupplierInvoice)
            && x.SourceDocumentId == sourceId))
            return "سند دفتر کل با مرجع این فاکتور قبلاً ایجاد شده است؛ از ثبت تکراری جلوگیری شد.";

        var journal = new FinanceJournal
        {
            CompanyId = CompanyId,
            Number = $"AP-INV-{invoice.Id:D10}",
            JournalDate = journalDate,
            FiscalPeriodId = period.Id,
            Status = FinanceJournalStatus.Approved,
            Description = $"ثبت فاکتور خرید {invoice.SupplierInvoiceNumber} - {supplier.LegalName}",
            SourceModule = "Procurement",
            SourceDocumentType = nameof(SupplierInvoice),
            SourceDocumentId = sourceId,
            CreatedByUserId = invoice.RecordedByUserId,
            CreatedAtUtc = invoice.RecordedAtUtc,
            SubmittedByUserId = invoice.RecordedByUserId,
            SubmittedAtUtc = invoice.MatchedAtUtc ?? invoice.RecordedAtUtc,
            ApprovedByUserId = invoice.ApprovedByUserId,
            ApprovedAtUtc = invoice.ApprovedAtUtc
        };
        db.FinanceJournals.Add(journal);
        await db.SaveChangesAsync();

        var journalLines = new List<FinanceJournalLine>();
        void AddDebit(FinanceAccount account, decimal amount, string description)
        {
            if (amount <= 0m) return;
            var baseAmount = decimal.Round(amount * exchangeRate, 4, MidpointRounding.AwayFromZero);
            if (baseAmount <= 0m) return;
            journalLines.Add(new FinanceJournalLine
            {
                CompanyId = CompanyId, JournalId = journal.Id, LineNumber = journalLines.Count + 1,
                AccountId = account.Id, Description = description,
                Debit = baseAmount, Credit = 0m, CurrencyCode = invoice.CurrencyCode,
                ExchangeRate = exchangeRate, ForeignDebit = amount, ForeignCredit = 0m,
                CounterpartyCode = supplier.SupplierCode, CounterpartyName = supplier.LegalName
            });
        }

        if (inventoryNet > 0m) AddDebit(inventoryAccount!, inventoryNet, "افزایش موجودی ناشی از فاکتور خرید");
        if (serviceNet > 0m) AddDebit(serviceAccount!, serviceNet, "هزینه خدمات تأمین‌شده");
        if (taxTotal > 0m) AddDebit(taxAccount!, taxTotal, "مالیات و عوارض خرید");
        var totalDebit = decimal.Round(journalLines.Sum(x => x.Debit), 4, MidpointRounding.AwayFromZero);
        if (totalDebit <= 0m) return "مبلغ بدهکار سند خرید معتبر نیست.";
        journalLines.Add(new FinanceJournalLine
        {
            CompanyId = CompanyId, JournalId = journal.Id, LineNumber = journalLines.Count + 1,
            AccountId = payableAccount.Id, Description = $"ایجاد بدهی بابت فاکتور {invoice.SupplierInvoiceNumber}",
            Debit = 0m, Credit = totalDebit, CurrencyCode = invoice.CurrencyCode,
            ExchangeRate = exchangeRate, ForeignDebit = 0m, ForeignCredit = invoice.TotalAmount,
            CounterpartyCode = supplier.SupplierCode, CounterpartyName = supplier.LegalName,
            DueDate = invoice.DueDateUtc.HasValue ? DateOnly.FromDateTime(invoice.DueDateUtc.Value) : null
        });
        db.FinanceJournalLines.AddRange(journalLines);
        invoice.FinanceJournalId = journal.Id;
        await db.SaveChangesAsync();
        await journalPosting.PostAsync(journal.Id, UserId);
        db.FinanceAuditEvents.Add(new FinanceAuditEvent
        {
            CompanyId = CompanyId, EntityType = nameof(SupplierInvoice),
            EntityId = invoice.Id.ToString(), ActionKey = "GeneralLedgerLinked",
            NewValue = $"JournalId={journal.Id};JournalNumber={journal.Number};Amount={invoice.TotalAmount};Currency={invoice.CurrencyCode}",
            UserId = UserId, OccurredAtUtc = now
        });
        await db.SaveChangesAsync();
        return null;
    }

    public async Task<IActionResult> OnPostRejectAsync(int id, string? rejectionReason)
    {
        if (!CanManage(await RoleAsync())) return Forbid();
        var reason = (rejectionReason ?? "").Trim();
        if (reason.Length is < 10 or > 1000)
            return await InvalidAsync("A rejection reason between 10 and 1000 characters is required.");
        var invoice = await db.SupplierInvoices.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == id);
        if (invoice is null) return NotFound();
        if (invoice.Status != SupplierInvoiceStatus.Disputed || invoice.RecordedByUserId == UserId)
            return await InvalidAsync("Only a disputed invoice can be rejected by an independent reviewer.");
        if (!await IsIndependentReviewerAsync(invoice))
            return await InvalidAsync("Invoice rejection requires an independent reviewer of the source transaction.");
        invoice.Status = SupplierInvoiceStatus.Rejected;
        invoice.RejectedByUserId = UserId;
        invoice.RejectedAtUtc = DateTime.UtcNow;
        invoice.RejectionReason = reason;
        db.ActivityLogs.Add(new PortalActivityLog {
            UserId = UserId, ActionKey = "procurement.invoice.rejected",
            Description = $"Supplier invoice {invoice.SupplierInvoiceNumber} rejected; reason: {reason}",
            EntityType = nameof(SupplierInvoice), EntityId = invoice.Id.ToString(), OccurredAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
        TempData["SupplierInvoiceNotice"] = $"Invoice {invoice.SupplierInvoiceNumber} rejected. The corrected document may be registered again.";
        return RedirectToPage();
    }

    private async Task<bool> IsInvoiceMatchStillValidAsync(SupplierInvoice invoice)
    {
        var order = await db.PurchaseOrders.AsNoTracking().Include(x => x.Lines)
            .SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == invoice.PurchaseOrderId);
        if (order is null) return false;
        foreach (var invoiceLine in invoice.Lines)
        {
            var poLine = order.Lines.SingleOrDefault(x => x.Id == invoiceLine.PurchaseOrderLineId);
            if (poLine is null || poLine.OrderedQuantity <= 0m) return false;
            decimal accepted;
            if (poLine.InventoryItemId.HasValue)
            {
                accepted = await (
                    from receiptLine in db.ProcurementGoodsReceiptLines
                    join lot in db.InventoryLots
                        on new { receiptLine.CompanyId, receiptLine.InventoryItemId, receiptLine.InventoryLotId }
                        equals new { lot.CompanyId, lot.InventoryItemId, InventoryLotId = lot.Id }
                    where receiptLine.CompanyId == CompanyId && receiptLine.PurchaseOrderLineId == poLine.Id &&
                          lot.QualityStatus == InventoryLotQualityStatus.Released
                    select (decimal?)receiptLine.Quantity).SumAsync() ?? 0m;
            }
            else
            {
                accepted = await db.ProcurementServiceAcceptances.AnyAsync(x =>
                    x.CompanyId == CompanyId && x.PurchaseOrderLineId == poLine.Id) ? poLine.OrderedQuantity : 0m;
            }
            var previouslyInvoiced = await db.SupplierInvoiceLines.Where(x =>
                    x.CompanyId == CompanyId && x.PurchaseOrderLineId == poLine.Id && x.SupplierInvoiceId != invoice.Id &&
                    db.SupplierInvoices.Any(h => h.CompanyId == CompanyId && h.Id == x.SupplierInvoiceId &&
                        h.Status != SupplierInvoiceStatus.Rejected))
                .Select(x => (decimal?)x.InvoicedQuantity).SumAsync() ?? 0m;
            var match = ProcurementInvoiceMatchingRules.Evaluate(poLine, invoiceLine.InvoicedQuantity, invoiceLine.UnitPrice,
                invoiceLine.DiscountAmount, invoiceLine.TaxAmount, accepted, previouslyInvoiced);
            if (!match.IsMatched || Math.Abs(invoiceLine.LineTotal - match.LineTotal) > 0.01m) return false;
        }
        return invoice.Lines.Count > 0;
    }
    private async Task<bool> IsIndependentReviewerAsync(SupplierInvoice invoice)
    {
        var order = await db.PurchaseOrders.AsNoTracking().SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == invoice.PurchaseOrderId);
        if (order is null) return false;
        var quote = await db.ProcurementQuotations.AsNoTracking().SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == order.QuotationId);
        var rfq = await db.ProcurementRfqs.AsNoTracking().SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == order.RfqId);
        var request = await db.PurchaseRequests.AsNoTracking().SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == order.PurchaseRequestId);
        if (quote is null || rfq is null || request is null) return false;
        var receivedBy = await db.ProcurementGoodsReceipts.Where(x => x.CompanyId == CompanyId && x.PurchaseOrderId == order.Id)
            .Select(x => x.ReceivedByUserId).ToListAsync();
        var serviceAcceptedBy = await db.ProcurementServiceAcceptances
            .Where(x => x.CompanyId == CompanyId && db.PurchaseOrderLines.Any(l => l.CompanyId == CompanyId && l.Id == x.PurchaseOrderLineId && l.PurchaseOrderId == order.Id))
            .Select(x => x.AcceptedByUserId).ToListAsync();
        return invoice.RecordedByUserId != UserId && order.CreatedByUserId != UserId && order.IssuedByUserId != UserId &&
            quote.RecordedByUserId != UserId && rfq.CreatedByUserId != UserId && rfq.EvaluatedByUserId != UserId &&
            request.RequesterUserId != UserId && request.OwnerUserId != UserId &&
            !receivedBy.Contains(UserId) && !serviceAcceptedBy.Contains(UserId);
    }
    private async Task<IActionResult> InvalidAsync(string message)
    {
        ModelState.AddModelError(string.Empty, message);
        await LoadAsync(PurchaseOrderId > 0 ? PurchaseOrderId : null);
        return Page();
    }

    private async Task LoadAsync(int? orderId)
    {
        var orders = await db.PurchaseOrders.AsNoTracking()
            .Where(x => x.CompanyId == CompanyId && x.Status != PurchaseOrderStatus.Draft && x.Status != PurchaseOrderStatus.Cancelled)
            .OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => new { x.Id, x.OrderNumber, x.SupplierId, x.Status, Currency = x.Lines.Select(l => l.CurrencyCode).FirstOrDefault() })
            .ToListAsync();
        var supplierIds = orders.Select(x => x.SupplierId).Distinct().ToArray();
        var suppliers = await db.ProcurementSuppliers.AsNoTracking().Where(x => x.CompanyId == CompanyId && supplierIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.LegalName);
        Orders = orders.Select(x => new OrderOption(x.Id, x.OrderNumber, suppliers.GetValueOrDefault(x.SupplierId, ""), x.Status, x.Currency ?? ""))
            .ToList();
        if (orderId.HasValue)
        {
            var order = await db.PurchaseOrders.AsNoTracking().Include(x => x.Lines)
                .SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == orderId.Value);
            if (order is not null)
            {
                SelectedOrderId = order.Id;
                PurchaseOrderId = order.Id;
                OrderLines = order.Lines.OrderBy(x => x.Id).Select(x =>
                    new OrderLineOption(x.Id, x.ItemDescription, x.Unit, x.OrderedQuantity, x.ReceivedQuantity,
                        x.UnitPrice, x.DiscountAmount, x.TaxAmount)).ToList();
                if (Lines.Count == 0)
                    Lines = order.Lines.OrderBy(x => x.Id).Select(x => new InvoiceLineInput {
                        PurchaseOrderLineId = x.Id, UnitPrice = x.UnitPrice
                    }).ToList();
            }
        }
        var invoices = await db.SupplierInvoices.AsNoTracking().OrderByDescending(x => x.RecordedAtUtc).Take(100).ToListAsync();
        var invoiceSupplierIds = invoices.Select(x => x.SupplierId).Distinct().ToArray();
        var invoiceOrderIds = invoices.Select(x => x.PurchaseOrderId).Distinct().ToArray();
        var invoiceSuppliers = await db.ProcurementSuppliers.AsNoTracking().Where(x => x.CompanyId == CompanyId && invoiceSupplierIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.LegalName);
        var orderNumbers = await db.PurchaseOrders.AsNoTracking().Where(x => x.CompanyId == CompanyId && invoiceOrderIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.OrderNumber);
        Invoices = invoices.Select(x => new InvoiceRow(x.Id, x.SupplierInvoiceNumber,
            orderNumbers.GetValueOrDefault(x.PurchaseOrderId, ""), invoiceSuppliers.GetValueOrDefault(x.SupplierId, ""),
            x.InvoiceDateUtc, x.TotalAmount, x.CurrencyCode, x.Status, x.Status == SupplierInvoiceStatus.Rejected ? (x.RejectionReason ?? x.MatchSummary ?? "") : (x.MatchSummary ?? ""))).ToList();
    }
}