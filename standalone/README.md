# UMI-MOM — standalone distribution

UMI-MOM can run without SabaWorkPortal, Tadbir, Holoo, CRM or any external database. The product API uses its own SQLite database; the optimization worker runs separately and communicates only through the product API.

## Local Docker deployment

1. Copy `standalone/.env.example` to `standalone/.env`.
2. Replace the bootstrap administrator password with a unique strong password (14+ characters, upper/lowercase, digit and symbol).
3. Optionally configure a SQL Server read-only connection string as described below.
4. From the repository root run:

```bash
docker compose -f standalone/docker-compose.yml up --build -d
```

Open `http://127.0.0.1:8080`. Product data persists in the `umi_mom_data` Docker volume. The Python optimizer is private to the compose network and is not published to the host.

To stop:

```bash
docker compose -f standalone/docker-compose.yml down
```

Do not add `-v` unless you intend to delete the product database volume.

## Authentication and access roles

- Initial administrator is bootstrapped from `UMIMOM_BOOTSTRAP_ADMIN_USER` and `UMIMOM_BOOTSTRAP_ADMIN_PASSWORD`.
- There is no public registration.
- Roles: Admin, DataAdmin, Analyst, Planner, Approver, Viewer.
- Only Admin can create local users. Connector profiles, tests and imports require Admin or DataAdmin.
- Cookie sessions are HttpOnly/SameSite Strict and authenticated write requests require antiforgery validation.

## Optional SQL Server connection

The product is fully usable with its native SQLite store. To grant it optional access to an existing SQL Server:

1. Create a dedicated SQL Server login/user with SELECT only on the exact tables and columns to be read.
2. Set `UMIMOM_CONNECTOR_PORTAL_READONLY` in the local `.env` file using a connection string for that read-only account.
3. In the UMI-MOM Data workspace, create a SQL Server profile and enter the matching environment-variable reference, e.g. `UMIMOM_CONNECTOR_PORTAL_READONLY`.
4. Define the table/column/key allowlist, test the connection and import a bounded read-only snapshot.

The connection secret is never entered into the UI or stored in the UMI-MOM SQLite database. SQL connections force encryption, reject untrusted server certificates, request read-only intent and verify write permissions on the allowed objects. Imports use generated SELECT-only queries with allowlisted identifiers; arbitrary SQL is not accepted. Imported rows are stored as local, hash-identified snapshots and are not silently substituted into calculations.

The first external adapter is SQL Server. PostgreSQL, REST services, ERP-specific APIs and controlled Excel/CSV ingestion remain future adapters. The product does not require any of them to operate independently.

## Current product scope

- Standalone project feasibility and scenario cash-flow engine with IRR/MIRR, payback, profitability index, DSCR and equity cash-flow metrics when all required inputs are supplied.
- Standalone order-economics engine mapped to DOC04.
- Project-scoped engineering item master with versioned multi-level bills of material, effective dates in the Persian calendar, draft editing, controlled approval and cycle prevention.
- Gross multi-level material explosion with per-component scrap allowance and consolidated item requirements.
- Project-scoped work centers and effective-dated production routings, including setup/run times, shift capacity, efficiency and shared-resource capacity checks.
- Capacity estimation aggregates all operations assigned to the same work center, selects the latest effective routing revision per sequence and reports shortfalls and bottlenecks.
- Inventory receipts create traceable lots in quarantine, record movement history and require a quality-document reference before release.
- MRP nets gross multi-level material requirements against released, unexpired lots and reports net shortages and suggested purchase quantities.
- Standalone market history, comparable pricing, demand forecast and governed opportunity scoring.
- Independent SciPy MILP flexible job-shop optimizer with calendars and labor/energy capacities.
- Optional read-only SQL Server connector with allowlists and local import snapshots.
- Local Identity authentication, role gates and antiforgery validation.
- Persian RTL Angular 20 UI.
- EF Core migrations and persistent SQLite data.
- Production order execution, full finite-capacity scheduling with shop calendars, inventory reservation/issues and purchase-order generation, cost roll-up, standalone quality inspection beyond incoming-lot release, maintenance, HSE and ergonomics workflows are still in development; the capacity check is an initial load estimate, not a released production schedule.

## Security boundary

This is an early independent product API, not yet a production-secured public service. It binds to loopback by default. MFA, password reset/recovery, detailed module permissions, user administration UI, security audit, backup/restore orchestration, secret-store integration, licensing and production HTTPS hardening remain. Do not expose it to LAN, internet or a public reverse proxy until these controls are complete.
