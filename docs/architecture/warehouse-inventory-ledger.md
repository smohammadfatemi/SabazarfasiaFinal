# Warehouse and inventory ledger

## Existing production schema

The module is built against the already-applied migration
`20261207110739_AddWarehouseInventoryLedger`. The production database was inspected
before implementation. The existing tables are:

- `InventoryItems`: company-scoped SKU, name, unit, reorder point and active state.
- `WarehouseLocations`: company-scoped location code, name, description and active state.
- `InventoryMovements`: immutable quantity movements linked to an item and a location
  through composite company keys.

All three tables were empty when the module was inspected. No production migration is
required for this implementation.

## Movement type contract

The production check constraint allows integer values 1 through 4. The application
defines their meanings as:

| Value | Meaning | Stock effect |
|---:|---|---:|
| 1 | Receipt | +quantity |
| 2 | Issue | -quantity |
| 3 | AdjustmentIncrease | +quantity |
| 4 | AdjustmentDecrease | -quantity |

Quantities are always positive and stored at precision 18,3. A transfer is represented
by an Issue at the source and a Receipt at the destination, using one shared reference
number and one database transaction.

## Safety rules

- EF query filters and write-boundary checks require an active company scope.
- Inventory movement foreign keys include CompanyId, preventing cross-company item or
  location references at the database level.
- Issue, adjustment-decrease and transfer-out operations run under SERIALIZABLE
  isolation and reject a movement that would make the source balance negative.
- Transfers write both ledger rows atomically.
- Catalog maintenance is restricted to SuperAdmin, CompanyAdmin and WarehouseManager.
  WarehouseStaff may record movements but cannot create catalog records.
- The ledger is append-only in the UI; corrections should be represented by compensating
  movements rather than editing historical rows.

## Validation

The module includes tenant-isolation tests, write-stamping tests, cross-company update
rejection tests, and movement-sign/transfer-balance tests.