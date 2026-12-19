# UMI-MOM — Module 1 traceability and implementation status

Source: `UMI_MOM_ماژول_اول_تحقیقات_بازار_و_هوشمندسازی_فرصت_فروش_v0.1.docx`, 66 paragraphs and 10 tables; extracted text lines 423–462 in `UMI-MOM_DOCX_Extracted_Audit.txt`.

## Requirements and formula map

| ID | Source requirement | Current implementation / gap |
|---|---|---|
| M01-01 | Standard market output: product, segment, period, quantity, price band, conversion probability and uncertainty | Market snapshot records product/segment/region/unit, Jalali period, scenarios, demand range, expected comparable price, source, quality and model version. Win probability is not inferred yet. |
| M01-02 | Minimum historical fields: date, product, quantity, net price, customer/segment, opportunity/order status, unit | Tenant-scoped monthly sales history records date range, product, segment, region, unit, quantity, optional net unit price, currency, source and data-quality score. Customer/order-level labels and CRM outcome linkage remain pending. |
| M01-03 | Demand forecast: \hat D(p,s,t)=f(X;θ) | First baseline engine implemented: Naive, 3-calendar-period moving average, and Seasonal Naive(12). It chooses the best available baseline by rolling-origin WAPE, with MAE/RMSE/Bias also recorded in service output. Advanced ETS/ARIMA/ML models remain pending. |
| M01-04 | Price elasticity: log-demand regression with controls; address price endogeneity and compare only equivalent prices | Price observations capture product, grade/specification, geography, currency, date, delivery terms, payment terms, volume, unit and source. Price elasticity is deliberately not estimated until enough comparable observations and confounder controls exist. |
| M01-05 | Opportunity conversion probability: logistic model or survival analysis with fixed horizon and leakage-safe features | Not yet trained or scored. A user-entered/manual win probability is not represented as a model prediction. Requires CRM opportunity history, consistent won/lost definition, horizon and decision-time feature snapshots. |
| M01-06 | Expected opportunity value: EV = Pr(Win) × E[Contribution | Win] − Expected_Acquisition_Cost | Not yet activated because calibrated win probabilities and reliable contribution/acquisition-cost histories are not yet established. |
| M01-07 | Backtesting, temporal splits, no future leakage, class-imbalance metrics and drift monitoring | Demand baselines use rolling-origin backtesting. Opportunity PR-AUC/Brier/calibration, drift and model registry monitoring remain pending until labels exist. |
| M01-08 | Do not treat capacity-limited sales as full demand | History captures a capacity-constrained flag; those observations are excluded from demand fitting without compressing calendar lags. |
| M01-09 | Versioned market facts and price observations | Added tenant-scoped SQL tables for sales history and price observations, with company filters, write boundary, unique/index constraints and validation constraints. |
| M01-10 | Standard output to Module 2; contractual quantities/prices remain from contract | Forecast snapshots are stored separately from contract/order values. Direct reference from the Module 2 evaluation to a market snapshot is still pending. |

## Baseline engine rules

- Historical records are monthly and use complete Jalali month boundaries.
- The period series must be gap-free; missing months must be completed rather than silently compressed.
- At least four unconstrained demand observations are required.
- Naive uses the latest unconstrained observation.
- MovingAverage3 uses exactly the previous three calendar periods and is unavailable if one is capacity-censored.
- SeasonalNaive12 uses exactly the same period twelve months earlier; it never shifts the lag to compensate for a censored month.
- Model selection uses only rolling-origin predictions on later unconstrained periods. WAPE is the primary selection metric; MAE breaks ties. MAE, RMSE, WAPE, Bias, training/backtest observation counts and a SHA-256 snapshot hash covering the exact training and comparable-price rows are persisted with each generated forecast.
- Lower/upper forecast values are forecast ± backtest MAE, floored at zero. This is an empirical error band, not a statistically calibrated confidence interval; ConfidenceLevel remains null.
- Price median is populated only when product, grade, geography, currency, unit, delivery terms, payment terms and comparable volume all match exactly. Even-sized samples use the arithmetic mean of the two middle observations. If no comparable observations exist, price remains null.
- Sales observed under capacity or inventory constraints are not interpreted as full market demand.

## Verification

- Application build: successful; existing unrelated warnings remain.
- Full test suite: 507 passed, 0 failed.
- Tests cover rolling-origin baseline choice, censored observations, exact seasonal lag, negative demand rejection, insufficient history, Jalali month boundaries and partial-month rejection.
- Migration `20261219162714_UmiMomMarketHistoryPrice` generated; idempotent SQL script regenerated.
- No migration applied to production. No GitHub push or Portal deployment.

## CRM outcome evidence instrumentation (2026-12-19)

- Confirmed CRM currently stores only the mutable current opportunity stage; the activity log text is not a normalized outcome dataset and cannot support reliable historical training labels.
- Added `CrmOpportunityStageEvent` as a tenant-scoped, append-only transition ledger. Opportunity creation records the initial stage; every later stage change records from/to stage, UTC timestamp, actor, loss reason, and snapshots of amount, currency, probability, expected close date and source.
- The event row is committed in the same transaction as opportunity creation. Stage-change event and opportunity mutation are saved together.
- Composite CompanyId/OpportunityId foreign key prevents cross-company linkage; EF query filter and tenant write boundary are applied; update/delete is blocked.
- No backfilled historical outcomes are fabricated. Existing CRM opportunities do not gain synthetic event rows; their legacy status must not be used as if its actual outcome date and prediction-time features were known.
- Fixed-horizon win/loss model remains blocked until enough prospectively captured event histories and point-in-time feature snapshots accumulate and pass temporal validation.
- Added two tests for tenant isolation/tenant assignment and append-only behavior. Full suite now: 509 passed, 0 failed, 0 skipped.
- Migration `20261219163926_UmiMomCrmOpportunityStageEvents` generated and included in the idempotent SQL script. It has NOT been applied to any database. No GitHub push or Portal production deployment.
