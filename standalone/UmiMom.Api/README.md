# UMI-MOM Standalone API

This project is independent of the Portal host and starts with its own SQLite database. When deployed behind the optional Portal gateway (UMIMOM_MODE=PortalIntegrated), requests explicitly marked X-UMI-Data-Mode: independent still use this product-owned database and local Identity accounts; only connected requests require verified Portal identity and use the per-company connected database.

Run: `dotnet run --project standalone/UmiMom.Api`

Default database: `data/umi-mom.db` beside application binaries. Set `UMIMOM_DATA_DIR` to choose a durable data directory. EF Core migrations are applied at startup; migration history is stored in the product database.

Set `UMIMOM_OPTIMIZER_URL` to the Python optimizer base URL (default `http://127.0.0.1:8001`). If the optimizer is not running, planning endpoints return 503 without affecting other modules.

## Authentication and roles
- Local ASP.NET Core Identity accounts are stored in the product's own SQLite database.
- No public registration endpoint exists.
- On first start, set `UMIMOM_BOOTSTRAP_ADMIN_USER` and `UMIMOM_BOOTSTRAP_ADMIN_PASSWORD` in the host environment. Password policy: at least 14 characters with upper/lowercase, digit and symbol.
- The bootstrap account is created only if it does not exist; its password is never reset automatically.
- Session uses an HttpOnly, SameSite=Strict cookie. State-changing authenticated requests require an antiforgery token.
- Roles: Admin, DataAdmin, Analyst, Planner, Approver, Viewer. Connector administration and imports require Admin or DataAdmin.
- User creation is Admin-only; public self-registration is disabled.

Auth endpoints:
- GET /api/auth/csrf
- POST /api/auth/login
- POST /api/auth/logout
- GET /api/auth/me
- GET|POST /api/auth/users (Admin only)

## Endpoints

### Project feasibility
- GET|POST /api/umi-mom/projects
- GET /api/umi-mom/projects/{id}/scenarios
- POST /api/umi-mom/projects/{id}/scenarios
- POST /api/umi-mom/scenarios/{id}/periods
- GET /api/umi-mom/projects/{id}/evaluation

### Order economics
- GET|POST /api/umi-mom/orders
- GET /api/umi-mom/orders/{id}/evaluation

### Market intelligence and opportunities
- GET|POST /api/umi-mom/market/sales-history
- POST /api/umi-mom/market/price-observations
- GET /api/umi-mom/market/price-benchmark
- GET|POST /api/umi-mom/market/forecasts
- POST /api/umi-mom/market/opportunities
- GET /api/umi-mom/market/opportunities
- POST /api/umi-mom/market/opportunities/{id}/score
- GET /api/umi-mom/market/opportunities/{id}/scores

### Production planning
- POST /api/umi-mom/planning/schedules
- GET /api/umi-mom/planning/schedules
- GET /api/umi-mom/planning/schedules/{id}

### Optional external data connectors (Admin/DataAdmin)
- GET|POST /api/umi-mom/connectors
- POST /api/umi-mom/connectors/{id}/test
- POST /api/umi-mom/connectors/{id}/import
- GET /api/umi-mom/connectors/{id}/snapshots
- GET /api/umi-mom/connectors/{id}/snapshots/{snapshotId}

### Health
- GET /api/umi-mom/health (anonymous)

## Current independent slices
- Versioned project feasibility cases, scenario probabilities, explicit period cash-flow and debt drivers, scenario NPV/IRR/MIRR, payback, discounted payback, profitability index, minimum DSCR, equity IRR when financing inputs are complete, expected NPV, probability/expected loss, weighted CVaR and peak liquidity deficit. No tax rate, WACC, finance rate or reinvestment rate is invented.
- Versioned order-economic assessment mapped to DOC04: contribution margin, relevant costs, expected order profit, break-even, margin of safety, minimum economic price, bottleneck contribution, liquidity/capacity/delivery gates and human-review recommendation.
- Market sales/price capture, exact-comparable price median and rolling-origin baseline demand forecast with source-snapshot lineage mapped to DOC03.
- Opportunity capture and immutable scoring snapshots mapped to DOC08. Expected value is withheld until a calibrated win-probability model is supplied; APS is withheld until weights are approved.
- Independent SciPy MILP flexible job-shop optimizer with calendars and labor/energy capacities, independent validation, and persisted schedule snapshots.
- Optional SQL Server connector with environment-variable secret references, allowlisted tables/columns, read-only permission checks and hash-identified local snapshots.

## Security and commercial boundary
The application now has local Identity authentication, role gates, password policy, lockout, SameSite cookies and antiforgery validation. It is still an early product build: MFA, password reset/recovery, detailed permission matrix, user-administration UI, security audit, backup/restore orchestration, encrypted secret store and production HTTPS/reverse-proxy hardening remain. It binds to loopback by default. Do not expose it to an untrusted network yet.
