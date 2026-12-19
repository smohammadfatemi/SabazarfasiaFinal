# UMI-MOM Angular Product UI

Independent Angular 20 frontend for the Universal Modular Industrial Management & Optimization Model.

## Product invariants
- The product runs with its own API and database; Portal/Tadbir/ERP/CRM integrations are optional adapters.
- Imported records retain source, extraction time, mapping version, unit, quality state and transformation lineage.
- Disconnecting any external source must not disable native capture, calculation, scheduling or reporting.
- External connectors are deny-by-default, explicitly granted, scoped and auditable. Read-only is the default.
- Missing inputs are never silently zero-filled. No autonomous dispatch or financial commitments.

## Build
- `npm install`
- `npm run build`

API contract begins at `/api/umi-mom`. The standalone API and its SQLite default store are developed separately from the Portal host.
