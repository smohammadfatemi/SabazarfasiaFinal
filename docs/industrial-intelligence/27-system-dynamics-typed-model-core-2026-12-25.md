# System Dynamics Typed Model Core — 2026-12-25

## Implemented and tested in the canonical desktop package
New source file:
- `angular-source/src/app/system-dynamics-model-core.ts`

Capabilities:
- Typed variables (stock, auxiliary, parameter), stock/flow definitions and directed causal links.
- Expression AST for constants, variable references, unary negation, addition, subtraction, multiplication and division.
- Unit dimension inference for equations; addition/subtraction require matching dimensions.
- Flow/stock dimensional validation using the configured time dimension.
- Validation for duplicate identifiers, missing equations, invalid stock initial values, unknown link endpoints, invalid delays and algebraic dependency cycles.
- Euler stock-flow simulation with explicit start/stop/step, bounded horizon and negative-stock guard.
- Directed simple-cycle enumeration and loop polarity classification (reinforcing for positive product; balancing for negative product).

## Tests
A focused test script passed on the Portal build host:
- Stock/flow transfer conservation over two Euler steps.
- Unit mismatch rejected for addition.
- Flow-to-stock dimensional mismatch rejected.
- Positive and negative feedback cycle classification.
- TypeScript compilation of the new module passed.
- Angular production build passed after adding the module.

## GitHub preservation
Repository: `smohammadfatemi/SabazarfasiaFinal`
Branch: `feature/umi-mom-industrial-intelligence-20261225`
Pull request: https://github.com/smohammadfatemi/SabazarfasiaFinal/pull/311
The new typed model core is preserved at `portal/umi-mom-ui/src/app/system-dynamics-model-core.ts`; the corresponding test is at `portal/umi-mom-ui/tests/system-dynamics-model-core.test.cjs`.

## Explicit limitations — do not claim full Vensim parity
- This is a new, isolated typed model core; it is not yet wired into the existing System Dynamics workspace or legacy runSystemDynamics engine.
- No graphical drag/drop editor, undo/redo, equation text parser, lookup tables, time-delay operators, RK solver, subscripting, optimization, or full Vensim function library yet.
- Auxiliary equation cycle detection is fail-closed; algebraic simultaneous equation solving is not implemented.
- Delay metadata is validated but delayed flow dynamics are not yet simulated.
- Unit dimensions are symbolic exponent maps; no unit registry, conversion system, affine units, or currency conversion exists yet.
- The current core supports Euler integration only.
- Existing production model remains heuristic and uncalibrated. No approved historical plant dataset has been imported; no plant digital twin claim is justified.
- No live plant data, production database or backend DLL was modified.

## Next engineering gates
1. Add a parser and editor-facing AST serializer with safe grammar and source spans.
2. Connect model variables and stock/flow graph to the UI with drag/drop, stable identity, keyboard alternatives, undo/redo and import/export.
3. Bind only validated model equations to the simulation runtime; keep the legacy engine behind a compatibility boundary until parity tests pass.
4. Implement discrete/continuous delay operators and test integration error/stability; compare Euler with a higher-order solver before promoting.
5. Add unit registry, canonical units and conversion; reject unknown dimensions in published models.
6. Implement loop visualization and causal tracing; clearly distinguish causal links from equation dependencies.
7. Add historical data import with provenance, approval, train/holdout separation, parameter estimation and residual diagnostics.
8. Add model versioning, review/approval, reproducible runs and rollback.
