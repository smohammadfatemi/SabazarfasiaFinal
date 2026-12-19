# Module 3 — Resource-aware flexible job-shop scheduling

Sources: DOC06, integrated mathematical model for the first three modules, and the supplied UMI-MOM FJSP Python prototypes v1.8.1–v1.8.7.

## Implemented standalone slice

A separate Python service uses SciPy MILP. It is independent of Portal and the .NET database.

- Job routes contain ordered operations.
- Each operation declares eligible machines and machine-specific processing durations.
- Machine availability calendars are explicit time windows; downtime is not inferred.
- Operation release periods are explicit.
- Labor and energy use per period are explicit, as are their period capacities.
- Binary time-indexed decisions select exactly one machine/start choice per operation.
- Constraints enforce route precedence, machine non-overlap, labor capacity, energy capacity and calendar feasibility.
- Initial objective: minimize makespan.
- Due-date tardiness is reported but is not yet included in the objective.
- Every solver result is independently revalidated before it is returned, including operation ownership, machine eligibility, duration, release, calendar, route precedence and resource rates/capacities.
- A feasible incumbent without a proven optimum is labeled separately.
- A .NET adapter calls the optimizer service; validated input/output JSON, SHA-256 input hash, solver version, model version, objective, makespan and approval flags are persisted in the standalone SQLite database.
- Angular planning workspace submits an explicit schedule request and displays the returned schedule and validation status.
- The API states that human approval is required and that no dispatch command is issued.

## Input discipline
- The request must explicitly provide all eligible machine calendars and all labor/energy capacities.
- Missing machine calendars, resource rates or capacities are validation errors; the service does not silently assume continuous availability or zero resource consumption.
- Operations without a feasible machine/calendar/time choice are rejected.
- The time-indexed model has a variable-count guard and bounded planning horizon/time limit.

## Prototype lineage and known boundaries
The supplied v1.8.1–v1.8.7 packages add progressively resource-aware FJSP, downtime calendars, feedback rescheduling, mid-operation recovery, risk/economic decision layers, integrated candidate evaluation and uncertainty. The current service implements the foundational time-indexed scheduling slice only. It does not yet claim the later prototype's recovery physics, stochastic duration scenarios, CVaR schedule re-optimization, setup/transfer penalties, quality/yield coupling or full economic objective.

## Required next integrations
- Integrate BOM/material availability, quality constraints, machine setup, maintenance calendars, shifts, labor skills and order priorities.
- Add the v1.8.2–v1.8.7 disruption/recovery/risk layers after reproducing their formulas and tests.
- Include tardiness, changeover, WIP, energy cost and order economic contribution in the objective only after traceable weights and source assumptions are validated.
- Keep scheduling suggestions separate from production dispatch and require authorized human release.
