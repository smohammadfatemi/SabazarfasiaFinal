# Project financial evaluation — formulas, input policy and limits

This slice extends the standalone project feasibility engine. It does not assume tax rates, financing rates, debt terms, or a WACC. Those values must be entered explicitly.

## Period cash flow
For each scenario and period:

`ProjectCF = Revenue - VariableOperatingCost - FixedOperatingCost - CapitalExpenditure - TaxPaid - ChangeInWorkingCapital + OtherNetCashFlow + SalvageValue`

- Positive change in working capital is a cash outflow; a negative change is a release.
- TaxPaid is an explicit period input. No tax rate or depreciation assumption is inferred.
- SalvageValue is included only when entered.
- OpeningAvailableCash changes the peak cash-deficit calculation, not NPV.
- Period 1 is the time-zero cash flow for NPV/IRR discount exponents.

## Investment metrics
- NPV: sum of each period's project cash flow discounted by the explicitly entered discount rate per period.
- Scenario IRR: bisection solution only when the cash-flow series has one sign change and a supported root is bracketed. Non-conventional or non-unique flows return null rather than a misleading single IRR.
- MIRR: available only when both finance and reinvestment rates are explicitly supplied. Negative flows are discounted at the finance rate; positive flows are compounded at the reinvestment rate.
- Payback: fractional-period recovery of cumulative undiscounted project cash flow.
- Discounted payback: fractional-period recovery of cumulative discounted project cash flow.
- Profitability Index: present value of positive project cash flows divided by the absolute present value of negative project cash flows.

## Financing coverage metrics
To calculate debt coverage and equity cash-flow return, every period must explicitly contain debt drawdown, interest expense, principal repayment and maintenance capex. Missing values are not interpreted as zero.

`CFADS = Revenue - VariableOperatingCost - FixedOperatingCost - TaxPaid - ChangeInWorkingCapital - MaintenanceCapitalExpenditure`

`DebtService = InterestExpense + PrincipalRepayment`

`DSCR = CFADS / DebtService`

The reported DSCR is the minimum ratio across periods with positive debt service. If no period has debt service, DSCR remains null.

`FCFE = ProjectCF + DebtDrawdown - InterestExpense - PrincipalRepayment`

Equity IRR is calculated from this residual cash-flow series only when the complete financing schedule exists and a conventional unique IRR is available. It is not a full shareholder-distribution model: dividend/distribution policy, share issuance, refinancing fees, tax-shield modeling and separate equity injections are not yet represented.

MaintenanceCapitalExpenditure is a subset of total CapitalExpenditure and may not exceed it.

## Scenario aggregation
- Expected NPV is the probability-weighted scenario NPV.
- Probability of loss and expected loss are probability-weighted.
- CVaR uses a weighted empirical tail with fractional boundary probability.
- IRR, MIRR, payback, PI and DSCR remain scenario-level metrics; they are not averaged into misleading project-wide ratios.

## Traceability and remaining work
The formulas align with the project feasibility/cash-flow and risk framing in DOC04 and the supplied financial/uncertainty workbooks. A full workbook-by-workbook formula reconciliation, tax/depreciation schedules, loan drawdown and repayment calendar, WACC build-up, DSCR covenants, scenario correlation/Monte Carlo, terminal value policy, and forecast-vs-actual reconciliation remain required before investment decisions can be automated. All approval remains human-controlled.
