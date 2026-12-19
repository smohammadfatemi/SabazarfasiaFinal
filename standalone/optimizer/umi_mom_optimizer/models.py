from __future__ import annotations

from pydantic import BaseModel, ConfigDict, Field, model_validator


class CalendarWindow(BaseModel):
    model_config = ConfigDict(extra="forbid")
    start: int = Field(ge=0)
    end: int = Field(gt=0)

    @model_validator(mode="after")
    def valid_window(self):
        if self.end <= self.start:
            raise ValueError("Calendar window end must be after start.")
        return self


class Operation(BaseModel):
    model_config = ConfigDict(extra="forbid")
    operation_id: str = Field(min_length=1, max_length=80)
    eligible_machines: dict[str, int]
    labor_per_period: float = Field(ge=0)
    energy_per_period: float = Field(ge=0)
    release_period: int = Field(ge=0)

    @model_validator(mode="after")
    def valid_resources(self):
        if not self.eligible_machines:
            raise ValueError("Every operation must have at least one eligible machine.")
        if any(not machine.strip() or duration <= 0 for machine, duration in self.eligible_machines.items()):
            raise ValueError("Machine identifiers must be non-empty and durations must be positive integers.")
        return self


class Job(BaseModel):
    model_config = ConfigDict(extra="forbid")
    job_id: str = Field(min_length=1, max_length=80)
    operations: list[Operation] = Field(min_length=1, max_length=40)
    due_period: int | None = Field(default=None, ge=1)


class ScheduleRequest(BaseModel):
    model_config = ConfigDict(extra="forbid")
    jobs: list[Job] = Field(min_length=1, max_length=50)
    time_horizon: int = Field(ge=1, le=240)
    labor_capacity_per_period: float = Field(ge=0)
    energy_capacity_per_period: float = Field(ge=0)
    machine_calendars: dict[str, list[CalendarWindow]]
    time_limit_seconds: int = Field(default=30, ge=1, le=120)

    @model_validator(mode="after")
    def validate_structure(self):
        job_ids = [job.job_id for job in self.jobs]
        if len(job_ids) != len(set(job_ids)):
            raise ValueError("Job identifiers must be unique.")
        operation_ids = [op.operation_id for job in self.jobs for op in job.operations]
        if len(operation_ids) != len(set(operation_ids)):
            raise ValueError("Operation identifiers must be globally unique.")
        eligible = {machine for job in self.jobs for op in job.operations for machine in op.eligible_machines}
        if eligible != set(self.machine_calendars):
            missing = sorted(eligible - set(self.machine_calendars))
            extra = sorted(set(self.machine_calendars) - eligible)
            raise ValueError(f"Machine calendars must exactly match eligible machines. Missing={missing}; extra={extra}.")
        for machine, windows in self.machine_calendars.items():
            if not windows:
                raise ValueError(f"Machine {machine} has no declared available calendar windows.")
            ordered = sorted(windows, key=lambda x: x.start)
            if ordered != windows:
                raise ValueError(f"Calendar windows for {machine} must be sorted.")
            if any(window.end > self.time_horizon for window in windows):
                raise ValueError(f"Calendar window for {machine} exceeds the planning horizon.")
            if any(a.end > b.start for a, b in zip(windows, windows[1:])):
                raise ValueError(f"Calendar windows for {machine} overlap.")
        return self
