# Optional external data connectors

## Product boundary
UMI-MOM owns its native SQLite data store and can operate without Portal, Tadbir, Holoo, CRM or any external database. A connector is an optional, explicitly configured read-only source. Imported data is copied into a local, hash-identified snapshot; it is not silently used in calculations until an authorized mapping/review step is implemented.

## First adapter: SQL Server
- A dedicated SQL Server login is required, with SELECT only on explicitly allowlisted objects.
- The profile stores server/database/schema metadata, an environment-variable secret reference and a JSON allowlist of schema/table/key/columns. It never stores the connection string or password.
- The secret reference must use the UMIMOM_CONNECTOR_ prefix. The actual connection string is configured on the host/container environment.
- Connections force encryption, reject untrusted server certificates, request read-only intent, disable MARS and set a short connection timeout.
- The connector checks database-level and allowed-object write/DDL permissions before reading.
- Queries are generated SELECT TOP (@take) statements with parameterized row limits and validated/quoted allowlisted identifiers. Arbitrary SQL and write operations are not accepted.
- A stable key column must be included in the allowlist and every import to make row identity/order reproducible.
- Imports are limited to 1,000 rows and 5 MB per snapshot.
- Each snapshot records source profile, object, selected columns, row count, imported timestamp, JSON payload and SHA-256 hash.

## UI workflow
1. Define a profile and allowed-object list.
2. Configure the referenced environment variable outside the UI.
3. Test the connection and read-only permissions.
4. Import selected allowlisted columns into a local snapshot.
5. Inspect snapshot data and its hash.

## Not yet implemented
- No live external SQL Server connection has been made or tested; a user-provided secret and network access are required.
- The connector does not yet map arbitrary external columns directly into native UMI-MOM sales, costs, BOM, machine, quality or maintenance entities.
- PostgreSQL, REST, ERP-specific services, Tadbir/Holoo adapters and controlled Excel/CSV ingestion are future adapters.
- Authentication/RBAC and connector-profile administration roles must be completed before enabling connectors on a shared network or internet-facing deployment.
