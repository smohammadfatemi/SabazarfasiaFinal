# Module 3 — Resource-aware flexible job-shop scheduling

Sources: DOC06, integrated mathematical model for the first three modules, and the supplied UMI-MOM FJSP Python prototypes v1.8.1–v1.8.7.

## Standalone optimizer slice

A separate Python service uses SciPy's MILP solver. It is independent of Portal and the .NET database.

- Job routes contain ordered operations.
- Each operation declares eligible machines and machine-specific processing durations.
- Machine availability calendars are explicit time windows; downtime is not inferred.
- Operation release periods are explicit.
- Labor and energy use per period are explicit, as are their period capacities.
- Binary time-indexed decisions select exactly one machine/start choice per operation.
- Constraints enforce route precedence, machine non-overlap, labor capacity, energy capacity and calendar feasibility.
- Initial objective: minimize makespan.
- Due-date tardiness is reported but is not yet included in the objective.
- Every solver result is independently revalidated before it is returned.
- A feasible incumbent without a proven optimum is labeled separately.
- The API states that human approval is required and that no dispatch command is issued.

## Input discipline
- The request must explicitly provide all eligible machine calendars and all labor/energy capacities.
- Missing machine calendars, resource rates or capacities are validation errors; the service does not silently assume continuous availability or zero resource consumption.
- Operations without a feasible machine/calendar/time choice are rejected.
- The time-indexed model has a variable-count guard and bounded planning horizon/time limit.

## Prototype lineage and known boundaries
The supplied v1.8.1–v1.8.7 packages add progressively resource-aware FJSP, downtime calendars, feedback rescheduling, mid-operation recovery, risk/economic decision layers, integrated candidate evaluation and uncertainty. The current service implements the foundational time-indexed scheduling slice only. It does not yet claim the later prototype's recovery physics, stochastic duration scenarios, CVaR schedule re-optimization, setup/transfer penalties, quality/yield coupling or full economic objective.

## Required next integrations
- Persist input snapshots, optimizer version, solver version, objective, gap, validation report and schedule result in the standalone SQLite store.
- Add a .NET API adapter and Angular planning workspace.
- Integrate BOM/material availability, quality constraints, machine setup, maintenance calendars, shifts, labor skills and order priorities.
- Add the v1.8.2–v1.8.7 disruption/recovery/risk layers after reproducing their formulas and tests.
- Keep scheduling suggestions separate from production dispatch and require authorized human release.
