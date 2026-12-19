# UMI-MOM Standalone API

This project is independent of the Portal host and starts with its own SQLite database.

Run: `dotnet run --project standalone/UmiMom.Api`

Default database: `data/umi-mom.db` beside application binaries. Set `UMIMOM_DATA_DIR` to choose a durable data directory. EF Core migrations are applied at startup; migration history is stored in the product database.

Set `UMIMOM_OPTIMIZER_URL` to the Python optimizer base URL (default `http://127.0.0.1:8001`). If the optimizer is not running, planning endpoints return 503 without affecting other modules.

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

### Optional external data connectors
- GET|POST /api/umi-mom/connectors
- POST /api/umi-mom/connectors/{id}/test
- POST /api/umi-mom/connectors/{id}/import
- GET /api/umi-mom/connectors/{id}/snapshots
- GET /api/umi-mom/connectors/{id}/snapshots/{snapshotId}

### Health
- GET /api/umi-mom/health

## Current independent slices
- Versioned project feasibility cases, scenario probabilities, period cash-flow drivers, expected NPV, probability/expected loss, weighted CVaR and liquidity deficit.
- Versioned order-economic assessment mapped to DOC04: contribution margin, relevant costs, expected order profit, break-even, margin of safety, minimum economic price, bottleneck contribution, liquidity/capacity/delivery gates and human-approval-required recommendation.
- Market sales/price capture, exact-comparable price median and rolling-origin baseline demand forecast with source-snapshot lineage mapped to DOC03.
- Opportunity capture and immutable scoring snapshots mapped to DOC08. Expected value is withheld until a calibrated win-probability model is supplied; APS is withheld until weights are approved.
- Independent SciPy MILP flexible job-shop optimizer with calendars and labor/energy capacities, independent validation, and persisted schedule snapshots.
- Optional SQL Server connector with environment-variable secret references, allowlisted tables/columns, read-only permission checks and hash-identified local snapshots.

## Security and commercial boundary
This is an early independent product API, not yet a production-secured public service. Authentication/RBAC, encrypted secrets, backup/restore orchestration, immutable human approval signatures and remaining industrial domains are still required. Do not expose it to an untrusted network. External systems are not required to run it.
