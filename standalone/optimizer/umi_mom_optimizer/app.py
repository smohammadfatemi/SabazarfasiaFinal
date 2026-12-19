from fastapi import FastAPI, HTTPException
from scipy import __version__ as scipy_version

from . import __version__
from .models import ScheduleRequest
from .solver import solve_schedule

app = FastAPI(title="UMI-MOM Optimizer", version=__version__)


@app.get("/health")
def health():
    return {
        "status": "ok",
        "product": "UMI-MOM Optimizer",
        "version": __version__,
        "solver": "scipy.optimize.milp",
        "solver_version": scipy_version,
    }


@app.post("/solve")
def solve(request: ScheduleRequest):
    try:
        return solve_schedule(request)
    except ValueError as exc:
        raise HTTPException(status_code=422, detail=str(exc)) from exc
    except RuntimeError as exc:
        raise HTTPException(status_code=500, detail=str(exc)) from exc
