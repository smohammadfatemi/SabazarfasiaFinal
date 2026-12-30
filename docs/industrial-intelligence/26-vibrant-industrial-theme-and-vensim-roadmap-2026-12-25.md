# UMI-MOM Industrial Intelligence — Theme Refresh and Vensim Completion Baseline
Date: 2026-12-25

## Verified live UI change
The canonical desktop package received a CSS-only theme refresh and was built and installed on the main Portal UI target.

- Canonical source package: `C:\Users\administrator.SABA\Desktop\ماژول جدید\UMI_MOM_v1_0_0_Final (1)\UMI_MOM_v1_0_0_Final`
- Changed source: `angular-source/src/app/app.component.css`
- Main Portal static target: `C:\SabaWorkPortal_Releases\20261224-umi-auth-returnurl\wwwroot\UMIMOM\app`
- Backup: `E:\SabaWorkPortal_Backups\UMIMOM-UI-before-vibrant-industrial-theme-20261225-195329`
- Build: PASS, Angular production build
- Bundle: `main-H4OKOZAQ.js`
- JS SHA-256: `48A031360CEE32F6A3D5CEA2F2FFED5D4DF80B1B1B1FAF70C97D4A9616DAE5AD`
- CSS: `styles-KDHDJO5Y.css`
- CSS SHA-256: `C126F9B67BC0BC1BB61403247AEB378F18B1BAB3BDFBF8BE1817E79AA30C206E`
- HTTP checks: index 200, JS 200, CSS 200
- Browser check: dynamics workspace opened; screenshot confirms light high-contrast canvas, teal industrial navigation, brighter cyan/amber/coral accents.
- Motion: subtle gear rotation, signal pulse, hover lift, SVG response; respects `prefers-reduced-motion`.

## Theme design tokens and intent
- Canvas: `#f2f8f6`; surface: `#ffffff`; secondary surface: `#e8f4f1`
- Main text: `#16353a`; muted text: `#55747a`; separators: `#c7ded8`
- Primary industrial teal: `#00a6a6`; gold signal: `#ffbf3f`; maintenance/copper accent: `#f07845`
- Sidebar gradient: `#103e46 -> #12636a -> #0d4c55`
- Semantic statuses: green success, amber warning, red fault.
- Principle: energetic but restrained; animation communicates state and never blocks interaction.

## Important source-control finding
The active canonical package is on the Portal desktop at the path above. The GitHub repository `smohammadfatemi/SabazarfasiaFinal` has a different Angular source layout at `portal/umi-mom-ui`; the canonical package's path `angular-source/src/app/app.component.css` does not exist on `main`. Do not claim that the live source tree is fully mirrored to GitHub until the two source trees are reconciled and the complete canonical source is committed. This document preserves the release evidence and design contract only.

## System Dynamics / Vensim audit baseline
Current engine source `system-dynamics-engine.ts` defines model version 1.1.1, a one-day step, and a fixed set of production/material/finished-goods/backlog calculations. The current model includes deterministic runs, Monte Carlo, Tornado sensitivity, heatmap and a historical backtest function. It remains a prototype and is not calibrated to approved plant history.

Known current equations/assumptions include:
- Effective capacity = nominal capacity × scenario capacity multiplier × uptime.
- Uptime is a heuristic: clamp(0.82 + 0.18 × maintenance compliance fraction, 0.5, 1).
- Gross production is limited by required production and raw-material availability.
- Good output applies scrap after gross production.
- Shipments consume finished goods and serve backlog before current demand.
- Replenishment uses a fixed 50% coverage trigger and target coverage.
- Contribution is revenue less a limited operating-cost proxy.

The model does not yet include a general equation graph, editable AST, stocks/flows as first-class model entities, arbitrary time-step solvers, unit/dimension inference, causal loop classification, model version governance, or approved factory calibration. The current causal-link editor remains descriptive and does not change model equations.

## Completion gates — do not mark complete until evidence exists
1. Graphical variable/connector editor: create, drag, select, delete, undo/redo, validation, stable IDs, keyboard accessibility, import/export.
2. Causal loops: directed cycle detection, polarity multiplication, reinforcing/balancing classification, delays and clear conceptual-vs-equation-bound status.
3. Stock/flow/time: stock state, inflow/outflow, initial values, integration methods (Euler initially, later RK where justified), time units and delay operators.
4. Equation engine: safe parser/AST, symbol resolution, dependency graph, cycle/undefined-variable checks, evaluation order, solver binding, deterministic tests.
5. Dimensional analysis: unit registry, base dimensions, conversions, equation-level compatibility and explicit unknown-unit blockers.
6. Calibration/validation: approved historical data, provenance, train/holdout separation, parameter estimation, MAE/RMSE/MAPE/bias, residual checks and independent sign-off.
7. Model governance: immutable published versions, scenario lineage, approval, rollback and role-based permissions.
8. UI/UX: graph editing, equation inspector, stock/flow palette, unit diagnostics, simulation timeline and animated flow visualization; all labels in Persian RTL.

## Email destination correction
The previous `info@vip-chef.com` destination is not confirmed as the developer's email. No developer email was found in the prior conversation context or targeted mailbox search. Keep this destination configurable and do not send user questions to an assumed address. Server-side email delivery and central question persistence remain unimplemented; `mailto:` is only a local email-client handoff.

## Release boundaries
This theme release changes only the Angular UI. No Backend DLL, API, production database, plant data, or GitHub main branch was changed. The new GitHub feature branch contains this evidence document; it does not yet contain the complete canonical Angular source or claim the Vensim gates are done.
