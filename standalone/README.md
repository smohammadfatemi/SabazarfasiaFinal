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

## Current product scope

- Standalone project feasibility and scenario cash-flow engine.
- Standalone order-economics engine mapped to DOC04.
- Standalone market sales/price capture and demand baseline forecasting mapped to DOC03.
- Independent SciPy MILP flexible job-shop optimizer with calendars and labor/energy capacities.
- Persian RTL Angular 20 UI.
- EF Core migrations and persistent SQLite data.

## Security boundary

The current package is intended for local evaluation on the same machine only. It binds to loopback by default and has no production authentication/RBAC yet. Do not expose it to LAN, internet or a public reverse proxy until authentication, authorization, HTTPS, secrets management, backup/restore, licensing and security review are complete.

External database connectors are optional by architecture but are not yet enabled. The native SQLite store is sufficient to operate the current product slices independently.
