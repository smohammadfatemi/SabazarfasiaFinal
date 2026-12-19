# Module 1 — Market Intelligence and Demand Forecasting

Source: DOC03, «ماژول اول: تحقیقات بازار و هوشمندسازی فرصت فروش».

## Implemented standalone slice

### Native data capture
- Sales history is captured by product, market segment, region, unit and continuous period number.
- Each observation records quantity, whether sales were censored by capacity constraints, a data-quality score, source name/reference and import timestamp.
- Duplicate product/segment/region/unit/period observations are rejected.
- Price observations require product, grade/specification, geography, currency, unit, observation date (Jalali at the UI/API boundary), delivery terms, payment terms and source evidence.
- Price benchmark comparisons require exact matching on all comparability dimensions. No implicit currency, grade, unit, freight or payment-term normalization is performed.

### Demand forecast
- Baselines: Naive, Moving Average 3, Seasonal Naive 12.
- Selection uses rolling-origin backtesting; WAPE is primary and MAE is the tie-break.
- Capacity-constrained sales remain in the period sequence but are excluded from demand fitting; seasonal lag is not compressed across censored periods.
- Requires at least four historical periods, four unconstrained observations and gap-free period numbering.
- Persists next-period forecast, selected method, MAE, RMSE, WAPE, bias, training/backtest counts, model version and SHA-256 input snapshot hash.
- Lower/upper values are forecast ± MAE, lower bounded at zero. The UI explicitly labels this as an MAE baseline band, not a calibrated confidence interval.

## Independent tests and runtime verification
- Rolling-origin baseline selection.
- Capacity-censored sales exclusion.
- Seasonal lag with censored periods preserved.
- Rejection of gaps and insufficient unconstrained history.
- Rejection of negative demand.
- Isolated SQLite HTTP smoke test inserted eight native sales periods, ran forecast for period 9 (100 units, WAPE 0), stored the model run and price observations, and returned the exact-comparable price median (110 from two observations).

## Not yet implemented
- Win-probability model calibrated on prospective, fixed-horizon CRM outcomes.
- Expected opportunity value until win probability and order contribution/acquisition-cost history are calibrated.
- Price elasticity with endogeneity controls.
- Competitor/market source ingestion, deduplication and confidence scoring beyond manual/source-referenced capture.
- Advanced ETS/ARIMA/ML model competition and temporal validation.
- Demand segmentation/clustering and market-share estimates.
- Scenario linkage to the order acceptance and full investment model.

No synthetic historical labels or fabricated market observations are used to activate these models.
