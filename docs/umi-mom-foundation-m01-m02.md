# UMI-MOM implementation — Foundation and economic evaluation (M01/M02 initial slice)
Date: 2026-12-19
Branch: feature/umi-mom-foundation-20261219
Base: origin/main at 0b33b2ccf560c9dd0d3e110b13d755ffcc60c26b

## Implemented in this slice
- Tenant-scoped EF entities for versioned market intelligence, opportunity assessment snapshots, order economic evaluation, period cash-flow projections, and immutable decision approvals.
- Composite tenant-safe foreign keys to existing CRM opportunities and sales orders.
- Company query filters and write-boundary registration for all new entities.
- Append-only enforcement for UMI-MOM approval/audit decisions.
- Database check constraints for forecast bands, probability/APS ranges, non-negative financial inputs and cash-flow periods.
- Economic evaluation service separates contribution margin, incremental attributable costs, opportunity cost, and shared overhead disclosure (shared overhead is not double-deducted).
- Break-even quantity derives from observed contribution per unit (not a manually keyed inconsistent margin).
- NPV, peak cash deficit and working-capital need remain null until a period-based cash-flow model is completed; no fake zero values are written.
- Authenticated Razor page at /UMIMOM for company-scoped economic evaluation capture and review.
- Navigation link added under CRM.
- EF migration: UmiMomFoundationM01M02.
- Idempotent SQL migration script generated at artifacts/UmiMomFoundationM01M02.sql.

## Verification
- Application build: successful.
- UMI-MOM focused tests: 7 passed.
- Full test suite: 487 passed, 0 failed.
- git diff --check: clean.

## Not yet implemented
- Market signal/forecast capture and forecasting backtests.
- Opportunity feature snapshots, gate engine, EV and APS scoring calibration.
- Cash-flow period/scenario builder, NPV and working-capital computation.
- Human approval UI and permission matrix.
- M03 WBS, capacity, routing and scheduling; M04-M13.
- MILP/CP-SAT engine correction and independent benchmark tests.
- Final RACI, external integration adapters and UAT.
- No production database migration, production install, or live-system data changes have been performed.
- Market forecast contract aligned with Module 1 table: BASE/LOW/HIGH/STRESS scenario, price basis, expected net price, data quality score and validity window.
