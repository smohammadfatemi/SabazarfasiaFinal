# UMI-MOM — standalone distribution

UMI-MOM can run without SabaWorkPortal, Tadbir, Holoo, CRM or an external database. The product API uses its own SQLite database; the optimization worker runs separately and communicates only through the product API.

## Local Docker deployment

From the repository root:

```bash
docker compose -f standalone/docker-compose.yml up --build -d
```

Open `http://127.0.0.1:8080`. Product data persists in the `umi_mom_data` Docker volume. The Python optimizer is private to the compose network and is not published to the host.

To stop:

```bash
docker compose -f standalone/docker-compose.yml down
```

Do not add `-v` unless you intend to delete the product database volume.

## Optional SQL Server connection

The product is fully usable with its native SQLite store. To grant it optional access to an existing SQL Server:

1. Create a dedicated SQL login/user with SELECT only on the exact tables and columns to be read.
2. Copy `standalone/.env.example` to `standalone/.env` and set the connection string locally. The real `.env` is ignored by Git.
3. In the UMI-MOM Data workspace, create a SQL Server profile and enter the matching environment-variable reference, e.g. `UMIMOM_CONNECTOR_PORTAL_READONLY`.
4. Define the table/column/key allowlist, test the connection and import a bounded read-only snapshot.

The connection secret is never entered into the UI or stored in the UMI-MOM SQLite database. SQL connections force encryption, reject untrusted server certificates, request read-only intent and verify write permissions on the allowed objects. Imports use generated SELECT-only queries with allowlisted identifiers; arbitrary SQL is not accepted. Imported rows are stored as local, hash-identified snapshots and are not silently substituted into calculations.

The first external adapter is SQL Server. PostgreSQL, REST services, ERP-specific APIs and controlled Excel/CSV ingestion remain future adapters. The product does not require any of them to operate independently.

## Current product scope

- Standalone project feasibility and scenario cash-flow engine.
- Standalone order-economics engine mapped to DOC04.
- Standalone market history, comparable pricing, demand forecast and governed opportunity scoring.
- Independent SciPy MILP flexible job-shop optimizer with calendars and labor/energy capacities.
- Optional read-only SQL Server connector with allowlists and local import snapshots.
- Persian RTL Angular 20 UI.
- EF Core migrations and persistent SQLite data.

## Security boundary

This is an early independent product API, not yet a production-secured public service. It binds to loopback by default and has no production authentication/RBAC yet. Do not expose it to LAN, internet or a public reverse proxy until authentication, authorization, HTTPS, secrets management, backup/restore, licensing and security review are complete.
