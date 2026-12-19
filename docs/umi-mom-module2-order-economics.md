# Module 2 — Order Economic Evaluation (DOC04 traceability)

Source: `DOC04.txt`, «ماژول دوم UMI-MOM: مدل ریاضی ارزیابی اقتصادی و تصمیم پذیرش سفارش».

## Formula mapping

| Requirement / formula | Implementation | Independent test |
|---|---|---|
| Unit contribution margin: (CM=P-v) | `OrderEconomicEvaluationService.Evaluate` | `Reproduces_Document_Four_Contribution_BreakEven_And_MinimumPrice_Example` |
| Expected order profit: (qCM-F-OC-FC-E[Loss]) | `ExpectedOrderProfit` | Same |
| Break-even quantity: ((F+OC+FC+E[Loss])/CM), only when (CM>0) | `BreakEvenQuantity` | Same; non-positive CM rejection test |
| Margin of safety quantity and percent | `MarginOfSafetyQuantity`, `MarginOfSafetyPercent` | Same |
| Minimum economic unit price: (v+(F+OC+FC+E[Loss]+TargetProfit)/q) | `MinimumEconomicUnitPrice` | Same |
| Contribution per bottleneck hour | `ContributionPerBottleneckHour` | Same |
| Working-capital gate | compares explicit need with available liquidity | Capacity/liquidity decision extension |
| ACCEPT / NEGOTIATE / REJECT / REVIEW | explicit decision rule with reason list | capacity, missing gate, negative CM and hard-blocker tests |
| Human approval distinct from model recommendation | `ApprovalStatus=PENDING_HUMAN_APPROVAL`, `RequiresHumanApproval=true` | Same |

## Source example independently reproduced

Inputs from DOC04 section 15:
- Quantity 1,000
- Net unit price 500,000 IRR
- Variable unit cost 320,000 IRR
- Incremental fixed cost 30,000,000 IRR
- Opportunity cost 10,000,000 IRR
- Incremental financing cost 5,000,000 IRR
- Expected quality/risk loss 0 in the explicitly illustrative example

Expected values:
- Unit contribution margin: 180,000 IRR
- Total contribution: 180,000,000 IRR
- Relevant costs: 45,000,000 IRR
- Simple expected order profit: 135,000,000 IRR
- Break-even quantity: 250 units
- Margin of safety: 750 units (75%)
- Minimum economic unit price before target profit: 365,000 IRR

The standalone test suite reproduces these values exactly.

## Decision safeguards

- Missing economic inputs are rejected by the API rather than silently set to zero.
- Missing capacity, delivery or hard-blocker confirmation yields REVIEW.
- A hard technical/legal/credit blocker or non-positive unit contribution margin yields REJECT.
- Capacity, delivery, liquidity or target-profit shortfall yields NEGOTIATE.
- ACCEPT is only a model recommendation. Every persisted result remains pending human approval.
- Every saved order case is versioned by code; previous versions are retained.

## Explicitly not yet complete

- Multi-product weighted contribution and break-even.
- Full order cash-flow schedule, time-value-of-money NPV, tax and currency conversion tied to this order case.
- Negotiation curve and price/win-probability optimization.
- Automatic capacity derivation from FJSP and material/BOM availability.
- Detailed cost-line ledger with source document/quote, effective date, confidence and ABC/TDABC driver lineage.
- Human approval workflow, append-only approval signatures and realized-outcome feedback.
- ML cost, collection-delay, scrap and duration prediction. No model is trained from fabricated labels.

These remain required before this module can be called complete or commercially production-ready.
