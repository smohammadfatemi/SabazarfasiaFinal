# Module 1 — Market Intelligence and Intelligent Sales Opportunities

Sources: DOC03, «ماژول اول: تحقیقات بازار و هوشمندسازی فرصت فروش», and DOC08, opportunity scoring and expected-value model.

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

### Opportunity scoring
- Opportunity inputs are versioned and source-independent.
- Expected contribution follows DOC08: EC = Q × (P − V) − Finc.
- Expected value follows DOC08: EV = p × EC − C, but is calculated only when a validated win probability, fixed prediction horizon, model version, complete economics and acquisition cost are all present.
- Without a calibrated win-probability model, EV remains null and the action remains REVIEW; no probability is invented.
- Hard blocker => STOP; incompatible capacity or non-positive expected value => NEGOTIATE; positive EV with compatible capacity remains REVIEW until risk thresholds and APS weights are approved. No automatic priority ranking is claimed.
- Each score is an immutable snapshot with feature JSON, reason list, model version and SHA-256 hash.
- DOC08 does not approve final APS weights; Action Priority Score is deliberately null until weights are approved and validated.

## Independent tests and runtime verification
- Rolling-origin baseline selection.
- Capacity-censored sales exclusion.
- Seasonal lag with censored periods preserved.
- Rejection of gaps and insufficient unconstrained history.
- Rejection of negative demand.
- Opportunity expected-contribution and EV calculations.
- Missing/un-calibrated probability leaves EV null.
- Hard blocker and capacity gates override positive economics.
- Isolated SQLite HTTP smoke test inserted eight native sales periods, ran forecast for period 9 (100 units, WAPE 0), stored the model run and price observations, and returned the exact-comparable price median (110 from two observations).

## Not yet implemented
- Win-probability model trained and calibrated on prospective, fixed-horizon CRM outcomes.
- APS weights after governance approval and backtesting.
- Price elasticity with endogeneity controls.
- Competitor/market source ingestion, deduplication and confidence scoring beyond manual/source-referenced capture.
- Advanced ETS/ARIMA/ML model competition and temporal validation.
- Demand segmentation/clustering and market-share estimates.
- Scenario linkage to the order acceptance and full investment model.

No synthetic historical labels or fabricated market observations are used to activate these models.
