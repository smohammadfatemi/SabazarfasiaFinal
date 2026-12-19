# UMI-MOM Standalone API

This project is independent of the Portal host and starts with its own SQLite database.

Run: `dotnet run --project standalone/UmiMom.Api`

Default database: `data/umi-mom.db` beside application binaries. Set `UMIMOM_DATA_DIR` to choose a durable data directory.

## Endpoints
- GET /api/umi-mom/health
- GET|POST /api/umi-mom/projects
- GET /api/umi-mom/projects/{id}/scenarios
- POST /api/umi-mom/projects/{id}/scenarios
- POST /api/umi-mom/scenarios/{id}/periods
- GET /api/umi-mom/projects/{id}/evaluation
- GET|POST /api/umi-mom/orders
- GET /api/umi-mom/orders/{id}/evaluation

## Current independent slices
- Versioned project feasibility cases, scenario probabilities, period cash-flow drivers, expected NPV, probability/expected loss, weighted CVaR and liquidity deficit.
- Versioned order-economic assessment based on the DOC04 contribution-margin, relevant-cost, break-even, margin-of-safety and minimum-price formulas, with explicit liquidity/capacity/delivery gates.

## Security and commercial boundary
This is an early independent product API, not yet a production-secured public service. Authentication/RBAC, database migrations and upgrade runner, backup/restore orchestration, encrypted secrets, optional external connector adapters, immutable human approval workflow and remaining industrial domains are still required. Do not expose it to an untrusted network. External systems are not required to run it.
