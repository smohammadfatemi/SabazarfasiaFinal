# UMI-MOM requirement traceability — Module 1

Source: `UMI_MOM_ماژول_اول_تحقیقات_بازار_و_هوشمندسازی_فرصت_فروش_v0.1.docx` (66 paragraphs, 10 tables), extracted audit lines 423–560.

| ID | Source requirement | Exact acceptance / formula | Current state |
|---|---|---|---|
| M01-01 | Market signal as first UMI-MOM input | Product, segment, quantity, period, price band, conversion probability, uncertainty | Partial schema/page; no full signal package yet |
| M01-02 | Minimum market data | Date, product, quantity, net price, customer/segment, opportunity/order status, unit | Partial: forecast capture; historic fact capture pending |
| M01-03 | Demand forecast | D_hat(p,s,t)=f(X;theta); residual uncertainty; baseline Naive, Seasonal Naive, Moving Average before ETS/ARIMA/ML | Not implemented; no training claim |
| M01-04 | Price elasticity | log(D+epsilon)=beta0+beta1 log(P)+beta2'Z+u; causal interpretation must control confounding/endogeneity | Not implemented |
| M01-05 | Opportunity conversion probability | Pr(Y=1|X)=sigmoid(beta0+beta'X); define horizon, win/loss, cutoff; consider survival analysis for variable sales cycles | CRM opportunity exists; validated scoring pipeline pending |
| M01-06 | Expected opportunity value | EV=Pr(Win)*E[Contribution|Win]-Expected_Acquisition_Cost; insufficient data must return data-insufficient/review state | Formula documented; not yet implemented |
| M01-07 | Temporal validation and leakage control | Time-based train/validation/test, rolling backtest, remove post-decision features | Not implemented |
| M01-08 | Metrics | Demand: MAE/RMSE/WAPE/Bias; opportunity: PR-AUC/ROC-AUC/Brier/calibration/Lift; price: MAE/interval coverage | Not implemented |
| M01-09 | Capacity-censored demand | Unfulfilled requested quantity and reason must be captured; observed sales must not be treated as total demand when capacity constrained | Pending historical demand table and capture |
| M01-10 | Comparable prices | Normalize grade, delivery location, freight, currency, payment terms, volume, date | Current page stores a free-text price basis; structured price-observation table pending |
| M01-11 | Drift and reproducibility | Track data/features/model/parameters/training date/test results; monitor drift and retire/review degraded models | Model version/source captured; model registry and drift monitoring pending |
| M01-12 | Standard output contract | market_signal_id, product/segment IDs, forecast period/qty/bounds, expected net price/currency/price_basis, optional win_probability/opportunity_id, scenario, model_version, data_quality_score, created_at, valid_until | Forecast subset stored; valid_until and full signal DTO pending |
| M01-13 | Data core | fact_sales_history, price_observation, demand_forecast, opportunity_score with customer/product/opportunity keys | Forecast record exists; sales history/price observation/opportunity score entities pending |
| M01-14 | Dashboard | Market demand/growth/bands/segments; sales funnel/conversion/age/cycle; comparable price; model quality; alerts/drift | Pending |
| M01-15 | Human decision boundary | Market prediction is analytical input only; actual order quantity, contractual price/payment terms come from order/contract; authorized role retains acceptance/pricing decision | Preserved: market page does not approve or create an order |

## Current implementation evidence
- `/UMIMOM/Market` stores a versioned forecast band and its evidence in the current company tenant.
- Scenario uniqueness includes BASE/LOW/HIGH/STRESS; no scenario overwrites another.
- Jalali parser tests cover Persian, Arabic, and Latin digits plus invalid dates.
- The page intentionally does not generate probability, EV, or an ML prediction until source-data coverage and temporal validation requirements are met.

## Pilot inputs still required before model training
- Approved pilot product/service and market segment.
- Weekly/monthly/quarterly forecast horizon.
- Historical sales and CRM opportunity extracts with event dates and win/loss outcomes.
- Comparable price fields and currency/delivery/payment terms.
- Capacity-constrained/unfulfilled demand history.
- Authoritative CRM/source-system ownership and access method.
