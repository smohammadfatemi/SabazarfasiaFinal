# UMI-MOM v1.8 scheduling and decision-layer static review

Review date: 2026-12-19
Scope: source code extracted read-only from the supplied v1.8.1-v1.8.7 ZIP packages. The original ZIPs and extracted source files were not modified. This is a static review; the Python packages have not been executed in the current Admin environment.

## Version map and verified capabilities

| Package | Implemented capability visible in source | Important boundary |
|---|---|---|
| v1.8 base | Flexible machine assignment, precedence, machine non-overlap, makespan MILP | No labor/energy capacity, calendars/downtime, materials, rolling rescheduling, or EWMA feedback. README explicitly lists these omissions. |
| v1.8.1 | Time-indexed FJSP MILP with machine non-overlap and cumulative labor/energy capacities; independent post-solve checks | Synthetic integer-time data and globally constant resource limits. No calendars or disruption recovery. |
| v1.8.2 | v1.8.1 resource model plus machine availability intervals and downtime-aware feasible start generation; independent checks | Calendars are illustrative input; setup, sequence-dependent setup, materials and plant integration are not present. |
| v1.8.3 | Event-triggered rescheduling, frozen completed operations, EWMA duration multipliers, resource/calendar constraints | The scenario deliberately triggers at a boundary with no operation in progress. The source explicitly defers mid-operation recovery to v1.8.4. EWMA observations are deterministic synthetic observations, not measured plant data. |
| v1.8.4 | Mid-operation recovery with elapsed/remaining work, frozen completed work, alternative-machine duration conversion and transfer setup penalty | Remaining work is approximated proportionally; source explicitly says process physics, scrap/rework, machine-specific quality capability and partial-batch handling are not modeled. |
| v1.8.5 | Risk/economic ranking of repair/transfer options using expected repair time, standard deviation premium, direct cost, quality exposure and expected lateness | Does not call the FJSP solver or recompute a schedule; source explicitly says this is the next integration step. Input distributions are supplied assumptions. |
| v1.8.6 | The actual integrated prototype: for each candidate, constructs a disruption calendar, converts interrupted work, re-solves the pending FJSP MILP, validates the candidate schedule, and ranks by direct + quality + schedule-lateness + repair-uncertainty cost | This is an integration step beyond v1.8.5. It is still synthetic and uses simplified remaining-work conversion and a linear uncertainty premium, not full Monte Carlo schedule simulation. Human approval is required; no dispatch command is issued. |
| v1.8.7 | Monte Carlo cost uncertainty, quantiles, CVaR-style tail metric, hard safety/qualification gates and risk-adjusted ranking | Does not re-solve the FJSP MILP for each draw and does not estimate distributions from historical CMMS data; source explicitly states both limits. |

## Confirmed defects / design risks to address before production

### D-18.7-01 — Lowest-cost probability compares unpaired random draws
In v1.8.7, a single RNG is passed sequentially to each alternative. Each alternative therefore receives a different independent sequence of repair-time and quality-risk draws. The code then stacks these unrelated samples by array index and counts which alternative is cheapest at each index. This does not estimate the probability that an alternative is cheapest under a common scenario. Use common random numbers / an explicit joint scenario model, or remove this metric.

### D-18.7-02 — CVaR tail calculation is approximate
The implementation computes a quantile threshold and averages every observation greater than or equal to it. With finite samples and ties/interpolated quantiles, the selected tail can contain materially more than the intended tail probability. Implement a correctly weighted empirical expected-shortfall estimator and test edge cases, ties and small sample sizes.

### D-18.5-01 — Missing repair-time scenarios silently become zero time
The expected repair-time helper returns (0, 0) when no scenarios are supplied. A repair alternative with missing scenarios can therefore receive no repair delay and no uncertainty premium. Missing distributions must be an explicit incomplete-data / infeasible state, not zero duration.

### D-18.5-02 — Scenario input validation is incomplete
Probability weights are checked only for their sum. Negative probabilities, negative durations/costs, invalid quality probabilities, and inconsistent option fields are not rejected consistently. Add schema/range validation before ranking.

### D-18.6-01 — Recovery physics are simplified
The integrated MILP correctly re-solves a candidate schedule, but transfer duration is calculated by proportional remaining-work conversion plus a fixed setup penalty. The uncertainty premium is lambda times repair standard deviation times expected lateness cost rate; it is not derived by sampling repair-time scenarios through the scheduling engine. This must remain a decision-support estimate until validated against actual routing, process qualification, scrap/rework and repair history.

### D-18.3-01 — EWMA scenario is not a real mid-operation recovery
v1.8.3 freezes only completed work and explicitly uses an event boundary with no operation in progress. It must not be presented as a general breakdown-recovery engine.

### D-18.4/6-01 — Remaining-work transfer requires process-specific calibration
Equivalent duration based on a ratio of nominal processing times assumes proportional work transferability. This is unsafe as a universal assumption for batch processes, thermal cycles, coating/cure processes, quality-critical operations, or operations where interruption causes scrap/rework. Model operation-specific restart/resume/transfer rules and mandatory quality gates.

## Evidence and execution status

- ZIPs were expanded to a separate review folder; supplied source packages were not changed.
- Source code was inspected for solver construction, constraints, event handling, frozen operations, recovery alternatives, risk calculations and explicit limitations.
- The package folders contain test_output.txt files with solver-optimal / independent-validation summaries, but those are supplied text artifacts, not proof that the current environment executed the scripts.
- The supplied output text also contains a later spreadsheet-runtime warmup traceback. This appears after the printed solver summary and must be separated from solver success/failure in any future reproducible execution report.
- Python/SciPy execution has not been reproduced on Admin. Do not claim these eight scripts were executed or passed in the current environment.
- Before implementation acceptance, port or integrate the validated model with reproducible tests covering infeasible cases, calendar boundaries, resource overload, frozen-work immutability, in-progress interruption, transfer eligibility, quality gates, deterministic seeds, common-random-number comparison, and CVaR calculation.

## Integration decision

Do not treat v1.8.5 and v1.8.7 as complete integrated scheduling engines. v1.8.6 is the supplied integrated MILP + risk/economics prototype and should be the principal starting point for the integrated recovery path, while retaining the stronger uncertainty treatment only after its statistical defects are corrected and linked to schedule re-optimization.
