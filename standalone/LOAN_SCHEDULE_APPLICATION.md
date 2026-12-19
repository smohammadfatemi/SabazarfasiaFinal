# Loan schedule application and approval boundary

The preview endpoint is non-mutating:

`POST /api/umi-mom/scenarios/{scenarioId}/loan-schedule/preview`

Applying a schedule is a separate, authenticated operation:

`POST /api/umi-mom/scenarios/{scenarioId}/loan-schedule/apply`

The caller must hold the Planner or Admin role. The request body is:

```json
{
  "schedule": {
    "principal": 900000,
    "ratePerPeriod": 0.02,
    "totalPeriods": 12,
    "disbursementPeriod": 1,
    "gracePeriods": 0,
    "repaymentMethod": "Annuity",
    "graceInterestMode": "PayInterest",
    "roundingDigits": 4
  }
}
```

Application rules:
- All target scenario periods must already exist and be consecutive.
- Existing financing values are never overwritten. Any populated debt drawdown, interest expense, or principal repayment rejects the entire application.
- Each period update is conditional on all three financing fields still being null. Updates run in one database transaction; a concurrent manual change causes rollback.
- The append-only security audit records the actor, scenario, input assumptions, affected period IDs, and key totals.
- The current model stores paid interest for debt service and equity cash-flow calculations. Therefore a grace schedule that capitalizes interest is previewable but not applicable until a distinct accrued/capitalized-interest field and its tax/cash-flow semantics are implemented.
- Applying a loan schedule does not create missing scenario periods, change operating assumptions, or approve any real-world borrowing or payment.

This is an application of an explicitly reviewed schedule to scenario data, not a financial commitment.
