# UMI-MOM — Module 1 market-intelligence vertical slice

## Implemented
- Authenticated Persian RTL page: `/UMIMOM/Market`.
- Captures product code/name, market segment, target region, unit, scenario (BASE/LOW/HIGH/STRESS), Jalali period, forecast point and lower/upper bands, expected net price and currency, price basis, data-quality score, confidence level, source name/reference, and model version.
- Lists the latest 100 records in the current company context.
- Validates Jalali date values (Persian, Arabic, and Latin digits), period order, scenario code, forecast-band ordering, data-quality/confidence ranges, and non-negative expected price.
- Retains provenance and model version. It intentionally does not generate an opportunity score or win probability until the exact scoring formula and gate criteria are reconciled against the source documents.
- Fixed the unique key to include scenario code, so multiple scenarios can coexist for the same product/segment/period/model. Updated EF migration, migration designer, model snapshot, and idempotent SQL script.

## Verification
- Application build: successful (existing warnings only).
- Test suite: 495 passed, 0 failed.
- Idempotent migration SQL regenerated successfully.
- `git diff --check`: clean at the last check before the final test addition; rerun before commit.

## Not done
- Not pushed to GitHub.
- Not deployed or migrated on Portal production.
- No production data was changed.
- Market scoring, opportunity assessment, automated ML/forecasting, approval gate, and full source-to-requirement traceability remain pending.
