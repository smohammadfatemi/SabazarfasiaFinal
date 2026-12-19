# UMI-MOM Optimizer Service

Independent Python optimization worker using SciPy MILP. It is not coupled to the Portal database.

## Run locally
```bash
python -m venv .venv
. .venv/bin/activate
pip install -r requirements.txt
uvicorn umi_mom_optimizer.app:app --host 127.0.0.1 --port 8001
```

## API
- GET /health
- POST /solve

The initial solver handles flexible job-shop scheduling with sequential job routes, machine eligibility/durations, machine availability calendars, operation release periods, per-period labor/energy capacities, and a makespan objective. It independently validates every returned schedule. Due-date tardiness is reported but is not yet part of the objective.

All resource capacities and calendars are explicit inputs. The service never invents machine availability, labor capacity, energy capacity or zero-valued resource usage. It returns a recommendation only; it does not dispatch work or issue machine commands.
