# UMI-MOM Standalone API

This project is independent of the Portal host and starts with its own SQLite database.

Run: `dotnet run --project standalone/UmiMom.Api`

Default database: `data/umi-mom.db` beside application binaries. Set `UMIMOM_DATA_DIR` to choose a durable data directory.

Endpoints:
- GET /api/umi-mom/health
- GET|POST /api/umi-mom/projects
- POST /api/umi-mom/projects/{id}/scenarios
- POST /api/umi-mom/scenarios/{id}/periods
- GET /api/umi-mom/projects/{id}/evaluation

Current scope is the first persisted feasibility vertical slice. This is not yet a production-secured public service: authentication, database migration runner, backup/restore orchestration, encryption, external connector adapters and remaining industrial domains are still required. Do not expose it to an untrusted network. External systems are not required to run it.
