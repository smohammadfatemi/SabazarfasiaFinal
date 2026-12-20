# UMI-MOM supplied source corpus — verified inventory

**Source folder on Admin PC:** `C:\Users\administrator\Downloads\ماژول جدید`

Inventory was read directly from the extracted source directory, not inferred from the archive title.

| Type | Count | Notes |
|---|---:|---|
| DOCX | 9 | Original requirements, architecture, role and mathematical-model documents |
| XLSX | 16 | Original calculation, financial, scheduling, quality, maintenance and data-model workbooks |
| ZIP | 8 | Python/FJSP and risk/decision prototype packages |
| Audit-corrected XLSX copy | 1 | Separate copy created for the financial-model sensitivity-formula correction; original workbook was not overwritten |
| **Total top-level files** | **34** | 9 + 16 + 8 + 1 |

The directory therefore reports 17 XLSX files because the corrected audit copy is present alongside the 16 original workbooks.

## Handling rules
- Preserve the original source files; corrections remain separate, versioned derivatives.
- Every requirement, formula, parameter, unit, constraint and expected result must be traced to a DOCX section, workbook sheet/cell/range, or prototype function.
- A prototype's included `test_output.txt` is not proof of an independently reproduced execution.
- Reconcile conflicting versions explicitly; filenames alone do not establish precedence.
- Record independent calculation reproduction, input assumptions, tolerances and test evidence.
- Do not copy source documents or workbooks to a public repository without explicit approval.
