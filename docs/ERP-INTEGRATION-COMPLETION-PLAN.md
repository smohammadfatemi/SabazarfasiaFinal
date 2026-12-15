# ERP Integration Completion — Baseline Audit and Delivery Plan

## Scope and baseline

- Repository: `smohammadfatemi/SabazarfasiaFinal`
- Delivery branch: `feature/erp-integration-completion`
- Baseline commit: `b72a09094c20fe8aa21bda1811e917e7ca525e93` (the release currently installed on Portal)
- Production target: `192.168.10.10`
- Rule: no release is complete until the approved artifact is deployed and verified on the Portal server.
- Company isolation, authorization, approval separation, audit trail, Persian/Jalali UX, and the three industrial-engineering reference documents are mandatory design constraints.

## Audit findings from the baseline source

The baseline contains real domain foundations, not just navigation placeholders:

- Finance: fiscal periods, chart of accounts, journals, posting service, bank accounts, payments, budgets, taxes, fixed assets, account-analysis mapping, and audited-report review pages.
- Procurement: suppliers, purchase requests, RFQs, quotations, purchase orders, goods receipts, service acceptance, supplier invoices, supplier payments, and payment allocations.
- Warehouse: items, locations, inventory movements, lots, quality status, and valuation methods.
- Manufacturing: BOM, production orders, material reservations/issues, routing/operations, output lots, cost entries, planning/MRP/CRP, traceability, and corrective actions.
- CRM: customers, opportunities, campaigns, quotations, quotation approvals and follow-ups.
- HR/payroll: personnel, employment orders, leave, payroll periods/slips.
- Projects, maintenance, reports and suggestions also have domain foundations.

These are source-code findings only. They do not prove that every workflow is fully tested or operational with live company data.

## Confirmed integration gap

### Supplier invoice/payment to General Ledger

Observed in source:

1. Supplier invoices are matched against purchase-order lines and quality-released receipts or accepted services.
2. An independent reviewer can approve a matched supplier invoice.
3. Approved invoices are listed in Finance > Payables.
4. Payment requests are submitted, independently approved, and can be marked Posted.
5. The current payment-posting handler changes `SupplierPayment.Status` to `Posted`, records the posting user/time and an activity log, but does not create or link a `FinanceJournal`.
6. Supplier invoice approval likewise makes the invoice eligible for payable processing, but does not itself create a posted GL voucher.

Therefore, the operational payable subledger exists, but the complete automatic GL integration is not yet demonstrated. Do not silently post journals until company-specific account mappings, fiscal period selection, currency/exchange-rate policy, and approval controls are explicit.

## Required integration contracts

### Procure to Pay

Purchase request -> approval -> RFQ -> supplier quotation -> award -> purchase order -> goods/service receipt -> quality release/service acceptance -> supplier invoice three-way match -> payable -> payment request -> payment approval -> payment execution -> GL voucher.

Acceptance:
- Each transition validates company scope, source-document status, quantity, currency, and independent approval.
- A receipt creates a quarantined lot; it must not become available stock until quality release.
- Duplicate callbacks/retries must not create duplicate receipts, invoices, allocations, or journals.
- The supplier invoice, payable, payment, bank/cash ledger, and GL voucher must retain immutable source-document references.
- Payment posting must be atomic with its GL journal creation/link, and idempotent.
- Missing or ambiguous account mappings must block posting with a clear actionable error; never guess accounts.

### Order to Cash

CRM customer/opportunity/quotation -> customer order -> availability/reservation -> pick/ship -> customer invoice -> receivable -> receipt/payment -> bank/cash ledger -> GL voucher.

Acceptance:
- A quotation is not a posted sale.
- Stock is reserved and issued only through approved warehouse transactions.
- Invoice quantities cannot exceed fulfilled quantities unless an explicit authorized exception is recorded.
- Customer receipts allocate against approved invoices and retain the bank/cash and GL source links.

### Plan to Produce

Demand -> MPS/MRP -> approved BOM/version -> capacity plan -> production order -> material reservation -> lot-specific material issue -> operation/labor/machine/downtime/energy capture -> quality inspection -> finished-goods lot -> costing -> GL/WIP/finished-goods accounting.

Acceptance:
- Preserve material genealogy at lot and component level.
- Respect the three industrial-engineering reference documents for the complete 0–100 material-to-finished-product route.
- Quarantined finished lots are not available for sale.
- Material, direct labor, machine, energy, quality, freight and overhead costs reconcile to order-level and product-level cost snapshots.
- Costing policy and valuation method are versioned per company and fiscal period.

### Hire to Pay

Employee master -> employment/contract -> attendance/leave/overtime -> payroll calculation -> payroll review/approval -> payroll slip -> payment batch -> GL voucher.

Acceptance:
- HR data is authoritative in the Portal; no live dependency on Tadbir.
- Payroll is calculated from approved attendance and contract rules.
- Payroll liabilities, deductions, employer charges, and net pay map to explicit accounts.
- Personal data is restricted by role and company.

## Delivery sequence

1. **Financial integration control plane:** company-specific mappings for AP, AR, inventory, WIP, finished goods, COGS, payroll liabilities, bank/cash, tax and variance accounts; effective dates; validation screen; audit log.
2. **Procure-to-pay posting:** create balanced, approved GL vouchers from approved supplier invoices and executed payments; link source records; idempotency and reversal tests.
3. **Order-to-cash:** customer order, reservation, shipment, invoice, receivable and receipt allocation.
4. **Inventory/manufacturing accounting:** quality release, material issues, finished goods, WIP and product costing.
5. **HR/payroll accounting:** approved payroll batch and linked GL voucher.
6. **Projects, maintenance, BI and management reporting:** reconcile operational KPIs with posted financial values.

## Release gates

- Build and all relevant automated tests pass.
- Add tests for company isolation, duplicate/retry behavior, approval separation, accounting balance, fiscal-period lock, currency conversion, rollback, and reversal.
- Migration is additive and reviewed; production data is backed up before deployment.
- Deploy the exact artifact built from the reviewed commit to Portal `192.168.10.10`.
- Verify database migration state, IIS site/app-pool state, readiness/login endpoints, and at least one end-to-end workflow using controlled test data.
- Never claim completion based only on a merged PR or green GitHub Actions run.
