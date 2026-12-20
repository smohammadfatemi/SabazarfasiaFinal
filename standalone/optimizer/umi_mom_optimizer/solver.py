from __future__ import annotations

from dataclasses import dataclass
from math import isclose
from typing import Any

import numpy as np
import scipy
from scipy.optimize import Bounds, LinearConstraint, milp
from scipy.sparse import lil_matrix

from .models import ScheduleRequest


@dataclass(frozen=True)
class _Choice:
    operation_id: str
    job_id: str
    operation_index: int
    machine: str
    start: int
    duration: int
    labor: float
    energy: float


def _fits_calendar(start: int, duration: int, windows: list[tuple[int, int]]) -> bool:
    finish = start + duration
    return any(start >= window_start and finish <= window_end for window_start, window_end in windows)


def solve_schedule(request: ScheduleRequest) -> dict[str, Any]:
    choices: list[_Choice] = []
    operation_choices: dict[str, list[int]] = {}
    calendars = {
        machine: [(window.start, window.end) for window in windows]
        for machine, windows in request.machine_calendars.items()
    }

    for job in request.jobs:
        previous_operation_id: str | None = None
        for operation_index, operation in enumerate(job.operations):
            operation_choices[operation.operation_id] = []
            for machine, duration in operation.eligible_machines.items():
                for start in range(operation.release_period, request.time_horizon - duration + 1):
                    if _fits_calendar(start, duration, calendars[machine]):
                        index = len(choices)
                        choices.append(_Choice(
                            operation_id=operation.operation_id,
                            job_id=job.job_id,
                            operation_index=operation_index,
                            machine=machine,
                            start=start,
                            duration=duration,
                            labor=operation.labor_per_period,
                            energy=operation.energy_per_period,
                        ))
                        operation_choices[operation.operation_id].append(index)
            previous_operation_id = operation.operation_id

    if any(not indices for indices in operation_choices.values()):
        empty = [operation_id for operation_id, indices in operation_choices.items() if not indices]
        raise ValueError(f"No feasible machine/calendar/time choices exist for operations: {empty}")

    variable_count = len(choices) + 1
    makespan_index = variable_count - 1
    if variable_count > 150_000:
        raise ValueError("Time-indexed model is too large; reduce operations or planning horizon.")

    rows: list[dict[int, float]] = []
    lower: list[float] = []
    upper: list[float] = []

    # Exactly one machine/start choice per operation.
    for indices in operation_choices.values():
        rows.append({index: 1.0 for index in indices})
        lower.append(1.0)
        upper.append(1.0)

    # Sequential route precedence within each job.
    for job in request.jobs:
        for previous, current in zip(job.operations, job.operations[1:]):
            row: dict[int, float] = {}
            for index in operation_choices[previous.operation_id]:
                choice = choices[index]
                row[index] = -(choice.start + choice.duration)
            for index in operation_choices[current.operation_id]:
                choice = choices[index]
                row[index] = row.get(index, 0.0) + choice.start
            rows.append(row)
            lower.append(0.0)
            upper.append(np.inf)

    # A machine can process at most one operation at a time.
    for machine in calendars:
        for period in range(request.time_horizon):
            active = {
                index: 1.0 for index, choice in enumerate(choices)
                if choice.machine == machine and choice.start <= period < choice.start + choice.duration
            }
            if active:
                rows.append(active)
                lower.append(-np.inf)
                upper.append(1.0)

    # Per-period labor and energy resource capacities.
    for period in range(request.time_horizon):
        labor_row: dict[int, float] = {}
        energy_row: dict[int, float] = {}
        for index, choice in enumerate(choices):
            if choice.start <= period < choice.start + choice.duration:
                if choice.labor:
                    labor_row[index] = choice.labor
                if choice.energy:
                    energy_row[index] = choice.energy
        if labor_row:
            rows.append(labor_row)
            lower.append(-np.inf)
            upper.append(request.labor_capacity_per_period)
        if energy_row:
            rows.append(energy_row)
            lower.append(-np.inf)
            upper.append(request.energy_capacity_per_period)

    # Makespan must be no earlier than every selected operation finish.
    for index, choice in enumerate(choices):
        rows.append({index: float(choice.start + choice.duration), makespan_index: -1.0})
        lower.append(-np.inf)
        upper.append(0.0)

    matrix = lil_matrix((len(rows), variable_count), dtype=float)
    for row_index, row in enumerate(rows):
        for column, coefficient in row.items():
            matrix[row_index, column] = coefficient

    objective = np.zeros(variable_count, dtype=float)
    objective[makespan_index] = 1.0
    integrality = np.zeros(variable_count, dtype=int)
    integrality[:makespan_index] = 1
    lower_bounds = np.zeros(variable_count, dtype=float)
    upper_bounds = np.ones(variable_count, dtype=float)
    upper_bounds[makespan_index] = request.time_horizon

    result = milp(
        c=objective,
        integrality=integrality,
        bounds=Bounds(lower_bounds, upper_bounds),
        constraints=LinearConstraint(matrix.tocsr(), np.asarray(lower), np.asarray(upper)),
        options={"time_limit": request.time_limit_seconds, "presolve": True},
    )

    if result.x is None:
        raise ValueError(f"No feasible schedule found. Solver status={result.status}; {result.message}")

    selected = [index for index in range(makespan_index) if result.x[index] > 0.5]
    schedule: list[dict[str, Any]] = []
    for index in selected:
        item = choices[index]
        schedule.append({
            "job_id": item.job_id,
            "operation_id": item.operation_id,
            "machine": item.machine,
            "start_period": item.start,
            "finish_period": item.start + item.duration,
            "duration": item.duration,
            "labor_per_period": item.labor,
            "energy_per_period": item.energy,
        })
    schedule.sort(key=lambda x: (x["start_period"], x["machine"], x["job_id"], x["operation_id"]))

    validation = validate_schedule(request, schedule)
    if not validation["passed"]:
        raise RuntimeError(f"Solver output failed independent validation: {validation['errors']}")

    completions: dict[str, int] = {}
    due_dates = {job.job_id: job.due_period for job in request.jobs}
    for item in schedule:
        completions[item["job_id"]] = max(completions.get(item["job_id"], 0), item["finish_period"])
    tardiness = {
        job_id: max(0, finish - due_dates[job_id])
        for job_id, finish in completions.items()
        if due_dates[job_id] is not None
    }

    return {
        "status": "OPTIMAL" if result.success else "FEASIBLE_NOT_PROVEN_OPTIMAL",
        "objective": "MINIMIZE_MAKESPAN",
        "makespan": int(round(float(result.x[makespan_index]))),
        "schedule": schedule,
        "job_completion_periods": completions,
        "tardiness_report_only_not_optimized": tardiness,
        "validation": validation,
        "solver": "scipy.optimize.milp",
        "solver_version": scipy.__version__,
        "optimality_gap": float(result.mip_gap) if getattr(result, "mip_gap", None) is not None else None,
        "solver_message": str(result.message),
        "requires_human_approval": False,
        "execution_permit_required": True,
        "dispatch_issued": False,
    }


def validate_schedule(request: ScheduleRequest, schedule: list[dict[str, Any]]) -> dict[str, Any]:
    errors: list[str] = []
    expected = {op.operation_id for job in request.jobs for op in job.operations}
    observed = [item["operation_id"] for item in schedule]
    if set(observed) != expected or len(observed) != len(expected):
        errors.append("Every operation must appear exactly once.")

    operations = {
        op.operation_id: op
        for job in request.jobs
        for op in job.operations
    }
    operation_owner = {op.operation_id: job.job_id for job in request.jobs for op in job.operations}
    by_id = {item["operation_id"]: item for item in schedule}
    windows = {
        machine: [(window.start, window.end) for window in values]
        for machine, values in request.machine_calendars.items()
    }

    for item in schedule:
        op = operations.get(item["operation_id"])
        if op is None:
            continue
        if item["machine"] not in op.eligible_machines:
            errors.append(f"{item['operation_id']} uses an ineligible machine.")
            continue
        if item["job_id"] != operation_owner[item["operation_id"]]:
            errors.append(f"{item['operation_id']} is assigned to the wrong job.")
        if not isclose(float(item["labor_per_period"]), op.labor_per_period, rel_tol=1e-8, abs_tol=1e-8):
            errors.append(f"{item['operation_id']} labor rate differs from the declared input.")
        if not isclose(float(item["energy_per_period"]), op.energy_per_period, rel_tol=1e-8, abs_tol=1e-8):
            errors.append(f"{item['operation_id']} energy rate differs from the declared input.")
        if item["duration"] != op.eligible_machines[item["machine"]]:
            errors.append(f"{item['operation_id']} duration does not match the selected machine.")
        if item["start_period"] < op.release_period:
            errors.append(f"{item['operation_id']} starts before its release period.")
        if not _fits_calendar(item["start_period"], item["duration"], windows[item["machine"]]):
            errors.append(f"{item['operation_id']} violates machine availability calendar.")

    for job in request.jobs:
        for previous, current in zip(job.operations, job.operations[1:]):
            if previous.operation_id in by_id and current.operation_id in by_id:
                if by_id[current.operation_id]["start_period"] < by_id[previous.operation_id]["finish_period"]:
                    errors.append(f"Precedence violated: {previous.operation_id} -> {current.operation_id}.")

    for machine in request.machine_calendars:
        machine_items = sorted((x for x in schedule if x["machine"] == machine), key=lambda x: x["start_period"])
        for previous, current in zip(machine_items, machine_items[1:]):
            if current["start_period"] < previous["finish_period"]:
                errors.append(f"Machine overlap on {machine}.")

    for period in range(request.time_horizon):
        active = [x for x in schedule if x["start_period"] <= period < x["finish_period"]]
        labor = sum(float(x["labor_per_period"]) for x in active)
        energy = sum(float(x["energy_per_period"]) for x in active)
        if labor > request.labor_capacity_per_period + 1e-8:
            errors.append(f"Labor capacity exceeded in period {period}.")
            break
        if energy > request.energy_capacity_per_period + 1e-8:
            errors.append(f"Energy capacity exceeded in period {period}.")
            break

    return {
        "passed": not errors,
        "errors": errors,
        "operation_count": len(expected),
        "scheduled_operation_count": len(schedule),
        "machine_calendar_count": len(request.machine_calendars),
    }
