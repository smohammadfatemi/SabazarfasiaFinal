import pytest
from fastapi.testclient import TestClient

from umi_mom_optimizer.app import app
from umi_mom_optimizer.models import ScheduleRequest
from umi_mom_optimizer.solver import solve_schedule, validate_schedule

client = TestClient(app)


def sample_request():
    return ScheduleRequest.model_validate({
        "jobs": [
            {"job_id": "J1", "due_period": 8, "operations": [
                {"operation_id": "J1-O1", "eligible_machines": {"M1": 2, "M2": 3}, "labor_per_period": 1, "energy_per_period": 2, "release_period": 0},
                {"operation_id": "J1-O2", "eligible_machines": {"M1": 2, "M2": 1}, "labor_per_period": 1, "energy_per_period": 1, "release_period": 0}
            ]},
            {"job_id": "J2", "due_period": 8, "operations": [
                {"operation_id": "J2-O1", "eligible_machines": {"M1": 2, "M2": 2}, "labor_per_period": 1, "energy_per_period": 1, "release_period": 0}
            ]}
        ],
        "time_horizon": 12,
        "labor_capacity_per_period": 2,
        "energy_capacity_per_period": 3,
        "machine_calendars": {
            "M1": [{"start": 0, "end": 12}],
            "M2": [{"start": 0, "end": 12}]
        },
        "time_limit_seconds": 10
    })


def test_solves_flexible_job_shop_and_independently_validates():
    result = solve_schedule(sample_request())
    assert result["validation"]["passed"] is True
    assert result["status"] in {"OPTIMAL", "FEASIBLE_NOT_PROVEN_OPTIMAL"}
    assert result["makespan"] >= 3
    assert len(result["schedule"]) == 3
    assert result["requires_human_approval"] is False
    assert result["execution_permit_required"] is True
    assert result["dispatch_issued"] is False


def test_machine_calendar_downtime_is_respected():
    request = sample_request()
    window_type = type(request.machine_calendars["M1"][0])
    request.machine_calendars["M1"] = [window_type(start=0, end=2), window_type(start=5, end=12)]
    result = solve_schedule(request)
    assert result["validation"]["passed"]
    assert all(
        item["machine"] != "M1" or item["finish_period"] <= 2 or item["start_period"] >= 5
        for item in result["schedule"]
    )


def test_operation_release_period_is_respected():
    payload = sample_request().model_dump()
    payload["jobs"][0]["operations"][0]["release_period"] = 4
    result = solve_schedule(ScheduleRequest.model_validate(payload))
    first = next(x for x in result["schedule"] if x["operation_id"] == "J1-O1")
    assert first["start_period"] >= 4


def test_infeasible_horizon_is_rejected():
    payload = sample_request().model_dump()
    payload["time_horizon"] = 1
    payload["machine_calendars"] = {
        "M1": [{"start": 0, "end": 1}],
        "M2": [{"start": 0, "end": 1}]
    }
    request = ScheduleRequest.model_validate(payload)
    with pytest.raises(ValueError):
        solve_schedule(request)


def test_api_health_and_solve_endpoints():
    assert client.get("/health").status_code == 200
    response = client.post("/solve", json=sample_request().model_dump(mode="json"))
    assert response.status_code == 200
    assert response.json()["validation"]["passed"] is True


def test_independent_validator_detects_tampered_resource_rate():
    request = sample_request()
    result = solve_schedule(request)
    altered = [dict(x) for x in result["schedule"]]
    altered[0]["labor_per_period"] += 1
    validation = validate_schedule(request, altered)
    assert validation["passed"] is False
    assert any("labor rate differs" in error for error in validation["errors"])
