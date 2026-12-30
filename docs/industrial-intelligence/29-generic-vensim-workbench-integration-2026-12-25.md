# Generic system-dynamics workbench integration — 2026-12-25

## Delivered

The previously isolated typed system-dynamics model core is now imported and called by the actual Angular dynamics workspace.

New workspace panel: `generic-vensim-workbench`.

Capabilities now exposed in the running UI:
- Editable generic model definition (JSON representation of an expression AST).
- Typed stock, auxiliary and parameter variable schema.
- Inflow/outflow definitions and stock endpoints.
- Expression AST evaluation for constants, variable references, negate, addition, subtraction, multiplication and division.
- Structural and dimensional validation, including stock/flow time-dimension consistency.
- Configurable start, stop and time step.
- Euler stock-flow simulation and a time-series result table.
- Feedback-loop detection and reinforcing/balancing classification.
- Resettable generic sample model. The sample is not a hard-coded limit on model count or variable count.

The panel is integrated into the existing system-dynamics page; it does not replace the legacy industrial scenario comparison tools.

## Verification

- Angular production build: PASS; output bundle `main-WBDSBYX4.js`.
- Generic workspace source contract: PASS.
- Generic model runtime test: PASS — 31 points over 30 days, stock starts at 100 and ends at 280 with inflow 10 and outflow 4, one balancing loop is detected, and an invalid stock/flow dimension is rejected.
- Existing typed-core test: PASS.
- Causal-loop editor contract: PASS.
- Scenario repository runtime: PASS.
- Scenario versioning contract: PASS.
- Dynamics rendering identity contract: PASS.
- Persian navigation contract: PASS — 10 workbook groups and 25 unique destinations.
- Main Portal HTTP index, JavaScript and CSS: 200; exactly one active main bundle.
- Browser opened the main Portal's independent-mode dynamics workspace. The browser check confirmed the deployed dynamics workspace and workbook-based Persian navigation. The generic workbench's button interaction was not independently exercised in the browser in this pass.

## Main Portal deployment

- Target: `C:\SabaWorkPortal_Releases\20261224-umi-auth-returnurl\wwwroot\UMIMOM\app`
- Backup: `E:\SabaWorkPortal_Backups\UMIMOM-UI-before-generic-vensim-workbench-20261225-202428`
- Bundle: `main-WBDSBYX4.js`
- SHA-256: `6874CC1863BD863632494D646B58EAA2E020836CB0FA0BE29F5448CF4B573847`
- HTTP: index 200, JS 200, CSS 200.
- Backend DLL, API and production database were not changed.

## Remaining Vensim-grade work

This is an important integration milestone, not a claim of full Vensim parity. The following remain:
1. Visual graph editor with node creation, drag/move, selection, deletion, connectors, undo/redo and graph-to-equation binding.
2. Equation text parser/editor and full expression authoring UX.
3. Actual delay operators and delay queues in the numerical engine. Existing causal-link delay metadata is not yet a simulated delay.
4. Additional solvers (RK4/adaptive methods), solver comparison and numerical stability controls. Current generic solver is Euler.
5. Unit registry, conversions, affine units and domain/currency dimensions beyond symbolic exponents.
6. Calibration/optimization, train/validation/holdout split, residual analysis and uncertainty-aware model fit.
7. Approved historical factory data, with schema, units, provenance and authorized mapping. No live plant data was imported or calibrated in this work.
8. Model persistence, version governance, multi-user access, server-side audit and release approvals. Current generic editor state is not a central governed model repository.

No real factory KPI, alarm or production action was inferred from the sample model.
