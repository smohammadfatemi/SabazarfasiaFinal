# UMI-MOM requirement traceability — Module 2

Source: `UMI_MOM_ماژول_دوم_مدل_ریاضی_پذیرش_و_ارزیابی_اقتصادی_سفارش_v0.1.docx` (95 paragraphs, 10 tables), extracted audit lines 561–735.

## Governing formulas
- Contribution per unit: CM(o)=P(o)-v(o).
- Operating/economic profit: Π(o,q)=q×CM(o)-F(o)-OC(o)-FC(o)-E[Loss(o)].
- Break-even quantity: Q_BE=(F+OC+FC+E[Loss])/CM, only when CM>0 and linear single-product assumptions hold.
- Margin of safety: MOS=q-Q_BE; MOS%=MOS/q.
- NPV: Σ NCF(t)/(1+r)^t, with discount rate period, currency, risk, and policy aligned.
- Period cash flow: NCF(t)=CashIn(t)-CashOut(t); cumulative cash is the running sum; working-capital need is max(0,-minimum cumulative cash).
- Scenario profit: E[Π]=Σ probability(ω)×Π(ω); loss probability and CVaR are separate risk measures.
- Minimum economic price: P_min=v+(F+OC+FC+E[Loss]+TargetProfit)/q, with limitations when price affects win probability or costs.

## Traceability
| ID | Requirement | Current state |
|---|---|---|
| M02-01 | Link to opportunity/customer/product and contractual quantity/price/version | Partly represented; order/version links and complete contract snapshot pending |
| M02-02 | Separate variable costs, attributable fixed costs, shared overhead, opportunity cost, incremental finance cost, and expected quality/risk loss | Service and entry form now distinguish these categories; shared overhead is disclosed, not double deducted |
| M02-03 | CM, profit, Q_BE and MOS/MOS% | Implemented for single-product linear evaluation; Q_BE now includes F+OC+FC+expected loss |
| M02-04 | Multi-product weighted contribution and bottleneck contribution per bottleneck-hour | Pending |
| M02-05 | Periodized NPV and correct rate conversion | Schema exists; user-facing cash-flow entry, rate-period conversion, and independent validation pending |
| M02-06 | Cash-in/cash-out schedule, cumulative cash, peak deficit and WC | Schema exists; complete input and calculation workflow pending |
| M02-07 | Scenario uncertainty, expected profit, probability of loss, CVaR | Pending |
| M02-08 | Capacity screening and opportunity cost based on best alternative, not arbitrary percentage | Opportunity cost is captured as an explicit input; capacity-derived calculation pending |
| M02-09 | Portfolio MILP with capacity, finance, hard gates, due dates and delay cost | Pending; no auto-acceptance |
| M02-10 | ACCEPT / NEGOTIATE / REJECT / REVIEW with human approval | Approval audit schema exists; full workflow and role authority pending |
| M02-11 | Negotiation alternatives and minimum price with price-win curve | Pending |
| M02-12 | ML predicts uncertain inputs only; deterministic accounting formulas remain explicit; optimizer recommends; authorized manager approves | Current deterministic costing only; ML and optimizer integration pending |
| M02-13 | Version each assessment against order_version and cost_version; preserve prior assessments | Assessment model has model/assumption snapshot; explicit order/cost version linkage pending |
| M02-14 | Backtest against actual costs, cash, delivery, capacity and realized outcomes | Pending; requires approved pilot history |
| M02-15 | No automatic contract commitment from model recommendation | Preserved; current page only stores an evaluation and does not approve/create an order |

## Current code change
The economic service now deducts attributable fixed cost, opportunity cost, incremental finance cost, and expected risk/quality loss from contribution. Break-even uses the same full decision-relevant cost numerator. Shared overhead remains disclosed rather than double-counted. Tests were updated to verify the formula. NPV/WC remain null unless a proper period cash-flow model is supplied.
