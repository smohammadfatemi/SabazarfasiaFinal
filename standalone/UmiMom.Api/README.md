# UMI-MOM Standalone API

This project is independent of the Portal host and starts with its own SQLite database.

Run: `dotnet run --project standalone/UmiMom.Api`

Default database: `data/umi-mom.db` beside application binaries. Set `UMIMOM_DATA_DIR` to choose a durable data directory. EF Core migrations are applied at startup; migration history is stored in the product database.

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

### Market intelligence
- GET|POST /api/umi-mom/market/sales-history
- POST /api/umi-mom/market/price-observations
- GET /api/umi-mom/market/price-benchmark
- GET|POST /api/umi-mom/market/forecasts

### Health
- GET /api/umi-mom/health

## Current independent slices
- Versioned project feasibility cases, scenario probabilities, period cash-flow drivers, expected NPV, probability/expected loss, weighted CVaR and liquidity deficit.
- Versioned order-economic assessment mapped to DOC04: contribution margin, relevant costs, expected order profit, break-even, margin of safety, minimum economic price, bottleneck contribution, liquidity/capacity/delivery gates and human-approval-required recommendation.
- Market sales history and comparable price capture, rolling-origin baseline demand forecast and source-snapshot lineage mapped to DOC03.

## Security and commercial boundary
This is an early independent product API, not yet a production-secured public service. Authentication/RBAC, encrypted secrets, backup/restore orchestration, optional external connector adapters, immutable human approval signatures and remaining industrial domains are still required. Do not expose it to an untrusted network. External systems are not required to run it.
