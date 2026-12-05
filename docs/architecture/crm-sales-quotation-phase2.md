# CRM sales quotation phase 2 — source-aligned implementation plan

## Source basis
This phase is based on the user's review of the existing Payam Gostar CRM and the supplied real quotation example for شرکت فرآوری مس درخشان تخت گنبد (quotation 986/پ/1404, dated 1404/05/20, seven YILMAZ motor-gearbox lines, two-day validity, 120-day production lead time, 100% payment, total 81,280,000,000).

The Payam Gostar review also identified a CRM structure with company/person separation, multiple contact responsibilities, hierarchical multi-select categories, two-stage lead sources, multiple phones and addresses, and sales-pipeline activities. The reviewed export contained 5,296 records and 91 columns. This is a structural reference only; it is not authorization to import those records or reproduce unknown column meanings.

## Current implementation boundary
The existing `CrmPriceRequest` is a structured request/quotation header with one optional amount, currency, status, owner, customer, tracking code, and validity. It is not yet a full multi-line proforma invoice. The current implementation intentionally has no item lines, technical-specification schema, payment/production terms, approval signatures, revisions, or final-invoice linkage.

## Phase 2 target: quotation document
Add a first-class quotation document while retaining `CrmPriceRequest` as the originating request and maintaining backward compatibility.

### Header fields
- Company-scoped sequential/human-readable document number with configurable prefix; preserve existing TrackingCode as immutable internal identifier.
- Customer and buyer contact; seller/owner.
- Issue date, validity duration/date, production lead time.
- Payment terms (including the source example's 100% payment), delivery/production terms, and commercial notes.
- Status lifecycle: Draft, Submitted, Quoted, PendingCommercialApproval, PendingFinanceApproval, Approved, SentToCustomer, Accepted, Rejected, Expired, Cancelled, Superseded.
- Explicit currency; never infer or silently default it.
- Revision number and immutable link to the superseded revision.

### Line items
Each quotation has 1..N lines. Each line stores product group, product/code, description, unit, quantity, unit price, discount, tax, duties/fees, and calculated line total. Use decimal precision and server-side calculations; do not trust browser-submitted totals. Preserve line ordering and a snapshot of the displayed product name/code so later catalog edits cannot rewrite historical quotations.

### Technical specifications
Support 1..N named technical attributes per line/document, with label, value, unit, display order, and optional source/reference note. Do not hard-code the source example's sixteen labels until the original labels and meanings are available.

### Audit and document integrity
- Every revision is a new immutable version after submission/approval; never silently overwrite an issued quotation.
- Record actor, timestamp, action, previous/new status, and revision.
- Finance approval and commercial approval are separate events and permissions.
- Final invoice linkage is a separate nullable relationship; accepted quotation amount is not automatically booked revenue.
- PDF/print layout comes after the data model and approval rules are tested.

## Phase 3: customer master data
- Separate organization/company from individual contacts.
- Multiple phones, emails, addresses, and contact roles per organization.
- Sales owner, support owner, and other responsibility assignments.
- Hierarchical multi-select customer categories.
- Two-level lead-source taxonomy.
- Sales pipeline stage and dated activity history.
- Preserve current single-name customer fields during migration; no destructive consolidation.

## Data migration and safety
- Do not import the 5,296-record Payam Gostar export into the portal. Use it only as a schema/reference source until each source column is mapped and approved.
- Do not fabricate the 16 technical specification labels, product codes, tax rates, or currency.
- Build migrations with the repository-pinned EF Core CLI 10.0.15; commit migration, designer, and model snapshot together.
- Add tenant-isolation, calculation, revision immutability, approval authorization, and migration integration tests.
- Keep PR #3 Draft. No merge, production deployment, or live database migration without explicit approval.

## Implementation order
1. Confirm model and page boundaries for quotation header and line entities.
2. Implement line-item persistence and server-side total calculation.
3. Add technical-specification records and commercial terms.
4. Implement revision and approval audit trail.
5. Add printable quotation document.
6. Extend customer master data with organization/contact and multiple contact methods.
7. Add lead source, categories, ownership, and pipeline reporting.
