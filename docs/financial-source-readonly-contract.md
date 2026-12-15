# External Financial Sources — Read-only Contract

## Scope of phase 1

This integration phase reads financial information from external systems. It does **not** create, update, delete, post, reverse, or approve records in the source system. No source data is imported into the Portal general ledger by the polling worker.

The Portal stores only connection settings, last-read status, row count, a SHA-256 fingerprint, and a short diagnostic summary. A user-initiated read displays the returned financial data in the Portal.

## Supported adapters

### 1. Tadbir Finance SQL profile

TadbirFinanceV1 reads the Tadbir fiscal-period and general-ledger schema through explicit SELECT statements against:

- dbo.__FiscalPeriod__
- dbo.__Transaction__
- dbo.__Article__
- dbo.__Account__

The adapter reads fiscal-period totals and a limited latest-journal preview. It distinguishes committed and balanced vouchers from drafts or unbalanced vouchers. It does not treat draft vouchers as posted accounting records.

### 2. Standard SQL views for other ERP/accounting systems

A different SQL Server product can expose three read-only views:

dbo.vPortalFiscalPeriods

| Column | Type |
|---|---|
| Id | int |
| Code | int |
| Name | nvarchar |
| StartDate | datetime2 |
| EndDate | datetime2 |

dbo.vPortalJournalSummary

| Column | Type |
|---|---|
| FiscalPeriodId | int |
| DocumentCount | bigint |
| PostedDocumentCount | bigint |
| UnpostedDocumentCount | bigint |
| LineCount | bigint |
| DebitTotal | decimal |
| CreditTotal | decimal |

dbo.vPortalLatestJournals

| Column | Type |
|---|---|
| Id | int |
| Number | int |
| Date | datetime2 |
| FiscalPeriodId | int |
| IsCommitted | bit |
| IsBalanced | bit |
| Description | nvarchar |
| LineCount | bigint |
| DebitTotal | decimal |
| CreditTotal | decimal |

The Portal account receives SELECT on these views only. The views belong to the source-system administrator and must not contain write-capable procedures or side effects.

### 3. Standard REST JSON feed

The Portal sends an HTTPS GET request only. The endpoint returns JSON with schemaVersion set to 1.0, for example:

~~~json
{
  "schemaVersion": "1.0",
  "sourceName": "Accounting system",
  "databaseName": "Finance",
  "periods": [
    {
      "id": 1,
      "number": 1404,
      "name": "سال مالی ۱۴۰۴",
      "startDate": "2025-03-21T00:00:00",
      "endDate": "2026-03-20T00:00:00",
      "documentCount": 1200,
      "postedDocumentCount": 1190,
      "unpostedDocumentCount": 10,
      "lineCount": 25000,
      "debitTotal": 1250000000.00,
      "creditTotal": 1250000000.00
    }
  ],
  "latestJournals": [
    {
      "id": 1001,
      "number": 1001,
      "date": "2026-03-20T10:30:00",
      "fiscalPeriodId": 1,
      "isCommitted": true,
      "isBalanced": true,
      "description": "نمونه سند",
      "lineCount": 4,
      "debitTotal": 2500000.00,
      "creditTotal": 2500000.00
    }
  ]
}
~~~

The endpoint must be a read-only reporting endpoint. The Portal does not send POST, PUT, PATCH, or DELETE requests. Basic and Bearer authentication are supported; credentials must never be embedded in the URL.

### SOAP

SOAP connection testing is available through the existing connector. A read adapter is added only after the provider's WSDL and the exact read-only operation names and response schema are mapped. The Portal must not guess SOAP operation names.

## Least-privilege requirements

For SQL Server:

- TLS encryption is mandatory and certificate validation is enabled.
- A dedicated Windows-integrated machine identity or dedicated SQL login is preferred.
- The identity must not be a member of sysadmin, db_owner, db_datareader, db_datawriter, or other administrative roles.
- The identity must have explicit SELECT on the required tables or views only.
- INSERT, UPDATE, DELETE, ALTER, CONTROL, TAKE OWNERSHIP, schema modification, and database creation permissions are rejected.
- ApplicationIntent=ReadOnly is an additional hint; it is not a substitute for permission enforcement.

## Polling and traceability

Each enabled connection has a configurable polling interval from 5 to 300 seconds (default 15 seconds). The worker reads due sources sequentially and records:

- Last read time (UTC)
- Success/failure state
- Returned row count
- SHA-256 fingerprint
- Short diagnostic summary

The on-demand page performs a fresh read and displays fiscal periods, document status, debit/credit totals, and the latest journal preview. A failed read is shown as a failed read; stale values are not presented as fresh.

## Audit and import boundary

Read-only source results are evidence for comparison and reconciliation. They are not automatically posted into the Portal ledger. Any later import or write-back phase requires a separate explicit approval, a separate adapter contract, a dry-run preview, idempotency controls, and a complete audit trail.
