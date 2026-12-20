# UMI-MOM Portal Integration Contract

## User-facing behavior

- The module is opened at `/UMIMOM` inside the existing SabaWorkPortal navigation and page shell.
- The Angular application is published under `wwwroot/UMIMOM/app` and is loaded from the Portal origin.
- The Portal remains the only sign-in, sign-out, account-recovery and active-company authority. UMI-MOM does not display or accept a second credential set in integrated mode.
- The current Angular interface and its module navigation are retained. The module is not rebuilt as a set of replacement Portal forms.

## Request and identity boundary

- Browser requests to `/api/umi-mom/*` and `/api/auth/*` are handled by the Portal gateway.
- The gateway requires an authenticated Portal user, a server-validated active company, and permission to the Portal Manufacturing menu.
- The gateway overwrites identity headers and forwards the request only to `http://127.0.0.1:8090`.
- The UMI-MOM API accepts integrated identity headers only from a loopback connection. Direct requests without the Portal gateway identity are rejected.
- The gateway maps Portal SuperAdmin to UMI-MOM Admin. CompanyAdmin receives DataAdmin; other users receive the operational Analyst/Planner/Viewer roles only after passing the Portal Manufacturing menu permission check.

## Tenant data isolation

- Integrated mode stores each company's UMI-MOM records in a separate SQLite database:
  `UMIMOM_DATA_DIR\tenants\company-{CompanyId}.db`.
- The active company ID is supplied by Portal middleware after membership validation; browser-provided company identifiers are not trusted.
- The existing standalone database `umi-mom.db` is not overwritten or automatically imported.
- No Tadbir, Holoo, CRM or Portal accounting data is copied as part of this deployment.

## Standalone commercial mode

- The API retains its standalone Identity and SQLite behavior when `UMIMOM_MODE` is not set to `PortalIntegrated`.
- Integrated deployment sets `UMIMOM_MODE=PortalIntegrated` only for the internal Portal engine instance.
- A separately distributed standalone installation continues to use its own login, database and deployment configuration.

## IIS deployment requirements

1. Keep the internal engine binding restricted to loopback, preferably `127.0.0.1:8090`. Do not expose port 8090 to LAN or Internet.
2. Keep the optimizer on its internal loopback address.
3. Set `UMIMOM_MODE=PortalIntegrated` and preserve the existing `UMIMOM_DATA_DIR` and `UMIMOM_OPTIMIZER_URL` values in the engine's IIS environment variables.
4. Grant the engine application-pool identity Modify access to the data directory and Read/Execute access to the published application directory.
5. Deploy the Portal package and the matching engine package from the same commit. Back up the current Portal release, engine application, standalone SQLite database and optimizer configuration first.
6. Verify Portal sign-in, active-company selection, `/UMIMOM`, API health, project creation, company-to-company data isolation, antiforgery protection, optimizer health and existing Portal regression checks.
7. Keep the previous engine and Portal release available for rollback until all checks pass.

## Rollback

- Restore the previous Portal release using the Portal release deployment procedure.
- Restore the previous engine application and its saved IIS configuration.
- Remove `UMIMOM_MODE=PortalIntegrated` only when restoring a standalone engine instance.
- Do not delete the per-company tenant database directory during rollback.
