# Desktop workbook navigation taxonomy

This manifest preserves the right-side navigation grouping derived from the desktop reference workbook `UMI_MOM_Plant_Test_Data.xlsx`.

- 25 workbook sheets are represented across Guide plus nine functional areas.
- 25 existing UMI-MOM workspace destinations are assigned exactly once.
- Persian group titles remain RTL and Persian-only.
- Each workspace item uses its existing section caption as its hover tooltip and accessible label; the navigation does not invent a new workflow or route for a workbook sheet that is already represented inside an existing workspace.

| Group | Workbook sheets | Existing workspace destinations |
|---|---|---|
| راهنمای اصلی | Guide | overview, management, guide, faq |
| تنظیمات | Settings | data |
| ماشین‌آلات و تقویم | Machines, Calendar | planning, ergonomics |
| سفارش‌ها، پیوندها و ساختار مواد | Orders, Links, BOM | engineering, production, execution |
| مواد، پیشنهادها و تحویل | Materials, Offers, Delivery | inventory, logistics |
| سناریوها، اثرات و نگهداری | Scenarios, Effects, Maintenance | market, feasibility, dynamics, optimization, maintenance |
| مالی، نقدینگی و اعتبار | Finance, Cash, Credit | finance, order-evaluation |
| ویژگی‌ها، سابقه خرابی و خط مبنا | Features, FailureHistory, Baseline | intelligence, quality, quality-management |
| واژه‌نامه و نمونه‌ها | Dictionary, Sample | governance |
| کنترل‌ها، دستورالعمل‌ها، مسئولیت‌ها و نتایج | Checks, SOP, RACI, Results | kanbo, reports |

## Verification

The standalone test `workbook-menu-taxonomy.test.cjs` checks the ten groups, all 25 source sheets, all 25 unique destinations and the absence of duplicate destination assignments.

## Source synchronization boundary

This file is a recovery manifest for the deployed canonical desktop package. The GitHub branch's existing Angular component is from a different/older source layout and is not overwritten with a partial component transplant. The live Portal deployment remains the verified canonical desktop package build; full Angular source-tree reconciliation is still a separate task.
