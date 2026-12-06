# CRM price requests and quotations

## Purpose

Replace the current free-text "درخواست قیمت" activity shortcut with a first-class, traceable sales record. A CRM activity remains the interaction timeline; a price request/quotation is a business document with its own lifecycle and reporting identity.

## Data model

Introduce a tenant-owned `CrmPriceRequest` entity with:

- `CompanyId`, `Id`: tenant boundary and primary key.
- `TrackingCode`: human-readable, company-unique reference generated server-side.
- `CustomerId`: required link to a customer in the same company.
- `OwnerUserId`: responsible salesperson; must be an active member of the same company at creation/assignment.
- `Subject`, `Description`: request scope and commercial notes.
- `Amount`: nullable decimal(18,2); null means not quoted yet, zero is a valid explicit amount.
- `CurrencyCode`: ISO-style 3-character code; require explicit value when an amount is entered. Do not silently assume a currency.
- `Status`: controlled lifecycle value: Draft, Submitted, Quoted, Accepted, Rejected, Expired, Cancelled.
- `RequestedAtUtc`, `QuotedAtUtc`, `ValidUntilUtc`, `CreatedAtUtc`, `UpdatedAtUtc`.
- `CreatedByUserId` and optional internal notes.

The first implementation should not add product-line items, tax calculation, discount logic, PDF generation, inventory reservations, or accounting integration. Those require confirmed business rules and should be separate increments.

## Tenant and integrity rules

1. Apply the same fail-closed query filter and write boundary used by `CrmCustomer`, `CrmActivity`, and `VoipCall`.
2. Use a composite foreign key `(CompanyId, CustomerId)` to `CrmCustomers(CompanyId, Id)`; cross-company customer links must be impossible at the database layer.
3. Enforce a unique index on `(CompanyId, TrackingCode)`.
4. Validate owner membership against active `CompanyMemberships` for the current company.
5. Validate amount as non-negative and precision-limited; require a 3-character currency code only when amount is supplied.
6. Validate date ordering: quoted date cannot precede request date; validity date cannot precede quote date.
7. Every create/update/status transition writes an audit event and a CRM timeline entry. Never use a free-text activity summary as the authoritative source for amount, status, or expiry.
8. All POST handlers require authentication, antiforgery protection (Razor Pages default), active company scope, and server-side validation.

## User workflow

1. Start a request from a customer profile or the CRM price-request register.
2. Select/confirm the customer and salesperson; generate tracking code on the server.
3. Save as Draft or Submitted.
4. Enter amount/currency and validity date when a quote is issued; transition to Quoted.
5. Record Accepted, Rejected, Expired, or Cancelled outcomes with timestamp and actor.
6. Show request history on the customer profile and summary metrics in the sales report.

## Reporting

Replace the current heuristic count based on `CrmActivity.Summary.StartsWith("درخواست قیمت")` with queries against structured records. Report counts by owner and period, with separate totals for submitted, quoted, accepted, rejected, expired, and open requests. Revenue must not be inferred from accepted quotations until the business confirms whether accepted quote amount equals booked sales.

## Migration and delivery gates

- Generate the migration with the repository's pinned EF Core CLI (10.0.15); do not hand-edit only the snapshot.
- Review migration Up/Down, generated designer, and snapshot together.
- Add tenant isolation tests for query filtering, company stamping, cross-company update rejection, missing-company write rejection, same-company customer FK, unique tracking code, and owner membership validation.
- Run the existing Release build, tenant regression tests, and `migrations has-pending-model-changes` workflow.
- Keep the PR draft and do not deploy or apply migrations to the live database without explicit approval.

## Open business rule

Currency is intentionally not defaulted. Before enabling quote entry with an amount, confirm the company's standard currency and whether multiple currencies are permitted. Until then, requests may be created without an amount and the currency remains explicit.
