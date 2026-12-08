# Tadbir personnel integration

## Source and verified scope

- Source database: `SABACOLL` on the Tadbir SQL Server.
- The personnel directory procedure `__PersonnelMinQuery__` excludes `Id <= 0`; its active filter is `LRes <> -1`.
- Metadata-only inspection found 239 rows in `__Personnel__`, of which 238 have a positive personnel ID. Among those 238, 96 are active and 142 inactive at the time of inspection.
- 238 people have an employment-order record in `__PayEmpHokm__`; one does not. One record lacks a department, position, and employment type mapping. Recheck these counts before each import because Tadbir data changes.

## Approved read-only field map

| Purpose | Source |
|---|---|
| Tadbir person ID | `__Personnel__.Id` |
| Personnel number | `__Personnel__.Code` |
| First and last name | `__Personnel__.Name`, `__Personnel__.Family` |
| Active flag | `__Personnel__.LRes` (`-1` means inactive in Tadbir's personnel query) |
| Latest employment order | `__PayEmpHokm__` selected by `EjraDate DESC, SodoorDate DESC, Code DESC` |
| Department | `__PayEmpHokm__.Vahed` -> `__PayOrg__.Code/Name` |
| Position | `__PayEmpHokm__.Post` -> `__PayPost__.Code/Name` |
| Job | `__PayEmpHokm__.Job` -> `__PayJob__.Code/Name` |
| Employment type | `__PayEmpHokm__.EType` -> `__PayEmpType__.Code/Name` |
| Effective date | `__PayEmpHokm__.EjraDate` |

## Explicit exclusions

Do not select, copy, log, or display national ID, birth-certificate number, father name, birth date, bank account, insurance identifiers, salary amounts, payroll details, password fields, password hashes, or other authentication secrets. Do not call Tadbir INSERT/UPDATE/DELETE procedures. Portal-side personnel CRUD remains separate from the source database.

## Connection security requirements

1. Use a dedicated SQL login with no server roles and no `db_owner`, `db_datareader`, `db_datawriter`, `db_ddladmin`, or `db_securityadmin` membership.
2. Grant only column-level SELECT on the fields listed above in the six source tables. Do not grant broad database reader access.
3. Use TLS with a certificate trusted by the Portal server. The current Tadbir SQL instance has no configured certificate; ODBC Driver 18 rejects the untrusted self-signed certificate when certificate validation is enabled.
4. Store the connection string in the Portal server's protected environment/secret store, not in source control or ordinary application settings.
5. The application reader enforces encryption, certificate validation, a short connection timeout, and rejects privileged SQL identities before reading personnel data.

## Current implementation state

- Portal personnel CRUD and tenant isolation are deployed.
- The live Tadbir read service and integration page are implemented but remain disabled until the dedicated read-only login and trusted TLS certificate are provisioned.
- No personnel records have been imported into the Portal database yet.