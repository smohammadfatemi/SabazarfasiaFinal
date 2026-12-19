# UMI-MOM Product Architecture — Standalone First

**Status:** binding architecture decision for product development  
**Product:** Universal Modular Industrial Management & Optimization Model (UMI-MOM)

## 1. Commercial product invariant

UMI-MOM MUST operate from zero in a clean installation without SabaWorkPortal, Tadbir, Holoo, CRM, ERP, MES, CMMS, QMS, a customer database, or an external data service. External systems are optional data sources and sinks. The core product must remain fully usable when every connector is disabled or disconnected.

A customer must be able to license and operate UMI-MOM as a standalone product with its own:
- application/API runtime and configuration;
- database, identity and role model;
- master data and reference catalogs;
- project, market, customer, product, process, BOM, routing, machine, calendar, shift, workforce, quality, maintenance and financial records;
- calculation, optimization and simulation engines;
- audit/event history, versioning, approvals and reports;
- backup, restore, export and migration tools.

## 2. Two operating modes, one domain model

### Standalone mode (default)
The product owns its data and workflows. A clean installation creates its own database and minimum reference data. Users can create all business records manually, import structured files, calculate, schedule, optimize, execute, trace and report without external connectivity.

### Connected mode (optional)
Administrators explicitly grant a connector access to a selected source. Connectors are adapters, not dependencies. Each connector must have:
- explicit enablement, named owner, purpose and expiry/review;
- least-privilege credentials held outside source control and encrypted at rest;
- table/endpoint and field allowlists; read-only by default;
- preview, mapping, units/currency/date normalization and validation;
- source-system identifier, source record identifier, extraction timestamp, source version/hash and mapping version;
- quarantine for invalid/incomplete/conflicting records;
- idempotent imports and a replayable import ledger;
- field-level lineage from imported values through transformations and calculations;
- clear conflict policy and human review for destructive or financially material changes;
- disconnect/revoke operation that does not disable standalone workflows.

No connector may silently make UMI-MOM's database dependent on a source database. No arbitrary live SQL write-back is allowed. Write-back, if ever enabled, requires a separate capability, explicit scope, approval, audit and idempotency.

## 3. Product layers

1. **Angular 20 UI:** independent RTL/Persian-ready SPA; responsive workspaces and role-based navigation.
2. **Standalone API:** versioned REST API and domain services, deployed independently of the Portal host.
3. **Domain model:** stable product-owned entities and identifiers; no Portal entity as a mandatory foreign key.
4. **Persistence:** SQLite for local/single-node evaluation and supported server database provider for commercial multi-user deployments; provider selection is deployment configuration.
5. **Calculation engines:** deterministic financial and operational models, Monte Carlo/risk, MILP/FJSP scheduling, validation and explainability.
6. **Integration fabric:** isolated adapters for SQL Server, PostgreSQL, REST, Excel/CSV and approved enterprise connectors.
7. **Governance:** append-only decision/audit records, data lineage, versioned assumptions, model versions, approvals and reproducible calculation snapshots.
8. **Operations:** health, structured logs, backup/restore, licensing, telemetry opt-in and upgrade/migration tooling.

## 4. Data ownership and traceability

Every material data item must be identifiable as one of:
- native UMI-MOM entry;
- imported external record;
- derived/calculated value;
- approved override;
- model-generated forecast/optimization result.

Store source type, source identifier, source record key, import batch, captured/recorded time, unit/currency, quality status, transformation/model version and links to the calculation run. Derived values must retain their input references and formula/model version. Corrections create new versions/events rather than erasing the evidence chain.

## 5. Calculation and safety principles

- Missing values are unknown, not zero. A calculation must state which required inputs are missing.
- Units, currencies, period calendars and date systems must be explicit and validated.
- Every run captures immutable inputs, model version, configuration, solver/runtime version, objective, feasibility status, optimality gap and warnings.
- Stochastic comparisons use documented joint scenarios/common random numbers where required; tail risk uses a mathematically correct weighted expected-shortfall definition.
- Optimization output is a recommendation until a human authorizes the action. No autonomous production dispatch, purchasing, payment or contractual commitment.
- Financial and engineering formulas must be reconciled to supplied UMI-MOM documents and workbooks and independently reproduced in tests.

## 6. Commercial deployment profiles

- **Desktop/single site:** local API + local database, no network dependency.
- **On-premises multi-user:** standalone API and supported server database in customer's network.
- **Cloud/private cloud:** isolated tenant deployment, customer-controlled identity and backup policy.
- **Embedded integration:** optional connectors to a customer's existing systems while the product retains its own source-of-truth data model.

## 7. Angular and GitHub quality gates

The Angular product UI is maintained separately from the Portal's existing analytics UI. Every pull request and push to the UMI-MOM development branch must run:
- Angular production compilation;
- .NET build and full regression suite;
- source/manifest integrity checks.

A green CI run is a necessary quality gate, not evidence of production deployment or user acceptance.

## 8. Source-of-truth for requirements

The supplied source folder and all Word, Excel and Python ZIP artifacts remain the primary requirements corpus. A traceability register must link each requirement/formula/assumption to its exact document section, workbook sheet/cell or code function, plus an independent test and implementation location. Conflicting versions are resolved in a decision register; no latest-looking filename is assumed authoritative without reconciliation.
