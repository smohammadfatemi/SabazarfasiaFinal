# Industrial Engineering Execution Baseline — Saba Zarf Asia Portal

Status: engineering baseline and deferred-deployment register. This document does not claim that unverified factory work or live-server changes are complete.
Production target: 192.168.10.10 only. Do not deploy to CRM or another host.

## 1. Governing reference
Derived from the management/industrial-engineering reference for the 30-day factory diagnosis. Preserve its four phases and ten domains. Use approved company records; synthetic/demo data must never be presented as factory facts.

Ten domains:
1. Organization, responsibilities, reporting lines, shifts and staffing.
2. Production lines, routings, capacities, cycle times, downtime, bottlenecks and scrap.
3. Equipment register, condition, failures, preventive maintenance and critical spares.
4. Product master, technical specifications, SKU mix, volume, returns and profitability.
5. Raw materials, specifications/COA, suppliers, purchase prices, inventory and supply risk.
6. Quality control, inspection plans, acceptance criteria, nonconformance, rework, returns and complaints.
7. Domestic sales, customers, channels, product mix, pricing and receivables.
8. Export history, target markets, documentation, standards, packaging and export pricing.
9. Finance and operational costs, cost of goods, scrap, downtime and hidden costs.
10. Marketing, brand, catalogue, website, packaging and market position.

## 2. Reference 30-day diagnostic sequence
| Phase | Days | Scope | Required outputs |
|---|---:|---|---|
| 1 | 1–7 | Organization, lines, products, key people, baseline records | Responsibility map, plant walk-through, product matrix, initial KPI register |
| 2 | 8–15 | Process maps, capacity/bottlenecks, raw materials, chemistry, QC, scrap, maintenance | Routing maps, capacity analysis, material dossiers, QC/scrap analysis, equipment risk list |
| 3 | 16–23 | Sales, product profitability, customers, competitors, brand and export | Sales/margin analysis, customer analysis, competitor review, export-readiness and pricing |
| 4 | 24–30 | Consolidation, SWOT, prioritization, improvement projects and dashboards | Current-state report, prioritized problem register, executive KPI dashboard, 90-day improvement plan |

The diagnostic plan does not imply fieldwork or data collection has occurred merely because software screens exist.

## 3. Portal operational workflow to implement

### A. Asset reliability / CMMS — next engineering workstream
- Equipment hierarchy: site, area, production line, asset, sub-assembly/component.
- Asset master: unique code, criticality, manufacturer/model/serial, location, commissioning, warranty, technical documents and status.
- Failure and maintenance history: timestamps, symptoms, failure modes, causes, actions, labor, parts, downtime and approval trail.
- Work requests, triage, work orders, assignment, safety checklist, execution, verification and closure.
- Preventive maintenance by calendar, operating hours, cycles or condition; generated work orders and overdue escalation.
- Spare-parts catalog and criticality; reserve/issue/return through the existing company-scoped warehouse ledger.
- Failure analysis: FMEA risk ranking, root-cause analysis and corrective/preventive actions.
- Reliability metrics: MTBF, MTTR, availability, planned-vs-unplanned maintenance, PM compliance, downtime and maintenance cost. Define denominators and data-quality rules first.
- Link downtime to production orders/lines and cost records without fabricating lost output or costs.
- Company isolation, role permissions, immutable audit history, Persian UI/date display and printable work orders.

### B. Production traceability and cost
1. Purchase/receipt and incoming quality inspection.
2. Lot/batch identification, warehouse put-away and traceable inventory ledger.
3. Approved, versioned multi-level BOM and routing with effective dates.
4. Production order release, material reservation and controlled issue/return.
5. Operation/shift reporting, machine and labor time, stoppages, WIP movements.
6. Scrap/rework capture with reason, source operation, quantity and disposition.
7. In-process/final quality decisions and genealogy from raw-material lot to finished-product lot.
8. Finished-goods receipt and reconciliation against consumed materials and output.
9. Actual cost roll-up: material valuation, direct labor, machine time, energy/overhead allocation, scrap/rework and variances.
10. Management KPIs and drill-through to source transactions.

Inventory and production postings must be transactional, concurrency-safe, tenant-scoped and auditable. Prevent negative stock and cross-company references. Valuation policy (FIFO/weighted average and other approved methods) must be explicit and tested; do not silently mix physical picking order with financial valuation.

### C. Quality and continuous improvement
- Incoming, in-process and final inspection plans with versioned specifications and sampling rules.
- Nonconformance, quarantine, disposition, rework, scrap, supplier corrective action and customer complaint links.
- Evidence, approvals and lot genealogy.
- Pareto, trend and root-cause analysis; distinguish measured data from estimates.
- CAPA actions with owner, due date, verification and effectiveness check.

### D. Management information
- Production: output, plan attainment, cycle time, yield, OEE only when all components are measured, downtime and bottlenecks.
- Quality: first-pass yield, nonconformance, scrap/rework, returns and complaint rates.
- Maintenance: MTBF, MTTR, availability, PM compliance, planned/unplanned work and cost.
- Inventory: on-hand, aging, turns, shortages, lot traceability and adjustments.
- Finance: actual product cost, material/labor/overhead split, variance and gross margin.
- Commercial/export: sales by SKU/customer/region, margin, receivables, export volume and conversion.
- Every metric exposes definition, unit, date range, source, refresh time and drill-through; no hardcoded sample values in production.


### E. Employee suggestion system (Nizam-e Pishnahadat) — mandatory module
This is a first-class continuous-improvement workflow, not a generic feedback form. It must be available to authorized employees and isolated by company.

**Submission and intake**
- Accept individual or team suggestions; capture contributors, department, shift, affected site/line/asset/product/process and submission date.
- Categories: safety/health/environment, quality, production methods/cycle time, material/yield/scrap, maintenance/reliability, energy/utilities, inventory/logistics, cost/productivity, HR/workplace, IT/digitalization, sales/customer experience and administration.
- Capture current-state problem, evidence/attachments, proposed change, expected benefit, stakeholders, implementation needs, risks and urgency.
- Issue a non-reusable tracking number; acknowledge receipt and expose status/history to the submitter. Confidential/anonymous-to-reviewer intake is policy-controlled and remains auditable by authorized administrators.

**Lifecycle and governance**
- Draft → Submitted → Completeness check → Expert review → Technical/economic/safety evaluation → Committee decision (approve / pilot / revise / reject / duplicate) → Planned → Pilot → Benefit verification → Reward approval → Closed / institutionalized.
- Route by category and organizational responsibility. Configure SLA, overdue escalation, reviewer conflict-of-interest declarations, quorum and approval limits.
- Evaluation records feasibility, technical risk, safety/environment and quality impact, capex/opex, owner, duration, dependencies, baseline and measurable target.
- Rejections/duplicates require a reason; allow one reconsideration request. Preserve immutable decision history.
- High-risk changes require formal change control and safety/quality/engineering approvals before trial or rollout.

**Pilot and verified benefits**
- Every pilot has an owner, scope, dates, risk controls, acceptance criteria, baseline, target, evidence plan and stop/rollback conditions.
- Classify benefits separately: recurring cash saving, one-time saving, added contribution margin, capacity released, quality/yield improvement, risk reduction, safety/environment, customer benefit and intangible learning.
- Finance validates monetary benefit from approved source transactions; process owners validate operational outcomes. Forecast/theoretical/unverified savings are never reported as realized.
- Record gross benefit, implementation cost, net benefit, realization period, evidence and verification owner. Prevent double counting across projects and KPIs.
- Successful pilots require controlled rollout, updated SOP/work instruction/training and 3/6/12-month effectiveness review as applicable.

**Recognition and rewards**
- Use a published, versioned and approved reward policy with configurable points/levels and monetary/non-monetary awards. System recommendations are not payment authorization.
- Criteria may include verified net benefit, safety/quality impact, effort, collaboration and sustained results. Never reward unsafe shortcuts or projections.
- Support team attribution and transparent allocation; committee/HR/Finance approval, budget check, payroll/benefit reference and payment status are access-controlled and audited.
- Keep reward records separate from payroll source-of-truth; integrate through an approved HR/Finance interface, never direct writes to Tadbir.

**Core records and controls**
- Suggestion, contributor, category, affected object, attachment/evidence, review assignment, evaluation, committee meeting/decision, pilot, baseline/measurement, benefit verification, implementation task, reward decision and audit event.
- CompanyId scope on every record and relationship; enforce read/write authorization, audit all status/score/reward changes, protect confidential submissions and prevent cross-company references.
- Version configurable forms, categories, scoring rubrics, SLAs, committee membership and reward policies with effective dates; historical decisions retain the policy version used.
- Persian RTL, Persian dates, accessible mobile-friendly submission, printable committee agenda/minutes and exportable reports.

**Dashboards and KPIs**
- Suggestions per 100 employees, participation rate, team/individual ratio and distribution by category/department/line.
- Median time to first review and decision, backlog, SLA compliance, approval/pilot/implementation conversion.
- Verified realized net savings, implementation cost, benefit by category and sustained benefit at 3/6/12 months.
- Link quality/yield/scrap, downtime/MTBF/PM, energy intensity and safety indicators to verified source records where available.
- Show denominator, date range, source, validation owner and refresh time; normalize departmental comparisons for headcount/shift/output where appropriate.

**Required integrations**
- Production: routing, cycle time, yield, scrap, setup and throughput.
- Quality/CAPA: nonconformance, root cause, corrective action and effectiveness.
- CMMS: failure, PM, downtime, spare parts and reliability.
- Inventory/finance: material consumption, stock accuracy, cost baseline and verified financial benefit.
- HR: employee/department identity and approved recognition.
- ITSM: digitalization and service-process improvements.

## 4. Architecture and release constraints
- System of record: SabaWorkPortal on 192.168.10.10; no alternate Portal deployment target.
- Multi-company isolation on every query, write, relationship, uniqueness constraint and background job.
- HR remains a local Portal domain synchronized through approved Tadbir web-service integration; Tadbir is not the runtime database dependency for HR.
- Tadbir/Holoo/AD and other systems integrate through explicit adapters and auditable sync jobs, not unauthorized direct coupling.
- Preserve warehouse ledger and migration history; inspect production schema before generating/applying migrations.
- Persian RTL, Persian date presentation, accessible forms, sortable tables, white/orange visual system and bundled/local fonts.
- Least-privilege roles and menu visibility; no menu link to an unfinished or unauthorized page.
- Backups and tested rollback before production schema changes.

## 5. Current known engineering state (2026-12-10)
- Repository: smohammadfatemi/SabazarfasiaFinal.
- Production target: 192.168.10.10.
- PR #34 (feature/production-bom-orders-foundation) introduces a limited BOM and production-order planning foundation. Its own description excludes real inventory reservation/issues, execution, WIP, actual scrap, quality and actual costing. Do not represent these capabilities as complete.
- PR #34 build/test check passed (160 tests reported in PR description); EF model validation failed because the model has changes since the last migration. The workflow log explicitly says: “Changes have been made to the model since the last migration. Add a new migration.”
- Investigate and correct the model/snapshot mismatch on a development branch. Then require build, full tests, EF pending-model validation, SQL script review and CI.
- No claim is made that PR #34 is merged, its migration applied to production, or its code deployed to IIS.
- Remote Desktop Commander reported Portal online but its monthly command quota exhausted. Server verification/deployment is blocked until access is restored; GitHub work can continue independently.

## 6. Mandatory deferred deployment gate
Do not deploy automatically when tool quota returns. First:
1. Reconnect to actual Portal and verify hostname, IIS site/app-pool, application path and SQL Server/database identity.
2. Confirm the master reference document is present and preserved on Portal.
3. Compare deployed commit/build with the GitHub release candidate.
4. Review pending migrations against live schema and backup/restore readiness.
5. Run Release build, all tests, model snapshot validation, migration script review and tenant-isolation/security tests.
6. Back up application and database; record backup identifiers and verify restore viability.
7. Deploy only to 192.168.10.10, with rollback package and maintenance window.
8. Smoke-test login, company switching/isolation, authorization, navigation, warehouse, correspondence, production and database health.
9. Record deployed commit SHA, migration IDs, timestamp, smoke-test evidence and rollback status.
10. Mark a workstream complete only after live verification.

## 7. Work queue
- [ ] Implement employee suggestion system end-to-end: intake, routing, committee review, pilot, verified benefits, rewards, audit, tenant isolation and KPIs.
- [ ] Diagnose and repair PR #34 EF model snapshot validation.
- [ ] Expand BOM UI from single material row to multi-line, multi-level, versioned BOM with controlled approval and effective dates.
- [ ] Implement production routing and operation reporting.
- [ ] Implement reservation, issue, return and transfer integration with warehouse ledger.
- [ ] Implement WIP, genealogy, actual scrap/rework and quality gates.
- [ ] Implement actual cost roll-up and variance reconciliation.
- [ ] Implement CMMS asset register and maintenance request/work-order lifecycle.
- [ ] Implement preventive maintenance, spare-parts integration, FMEA and reliability KPIs.
- [ ] Add end-to-end tests for tenant boundaries, concurrency, stock integrity, traceability, auditability and cost reconciliation.
- [ ] Prepare one ordered, reviewed release package for Portal after server access is restored.

## 8. Data integrity rule
Synthetic datasets are for UI/test development only and must be labelled synthetic. Never report them as actual Saba Zarf Asia factory performance. Unknown values remain unknown until supported by source records or approved measurement.

## 9. Verified EF snapshot finding
The current PR #34 branch's PortalDbContext registers ProductionBom, ProductionBomLine and ProductionOrder in its DbSets, entity configuration and tenant query filters. The checked-in PortalDbContextModelSnapshot.cs fetched from the same branch contains neither ProductionBom nor ProductionOrder. This is direct evidence consistent with the failed has-pending-model-changes workflow. Do not hand-edit or deploy a guessed snapshot. Generate the migration and updated snapshot using the repository's pinned EF Core 10.0.16 tooling in a controlled build environment, review the generated diff, then rerun model validation and all tests.


- Deployment target is only `192.168.10.10`.
- Release security gate: deploy with patched .NET / ASP.NET Core 10.0.16 runtime and Identity/EF standalone packages; verify installed Portal runtime before IIS cutover.
- Suggestion evidence files default to `%ProgramData%\\SabaWorkPortal\\Suggestions` (outside webroot). Before enabling uploads on Portal, grant Modify only to `IIS AppPool\\SabaWorkPortal`, verify backup/restore coverage, and enable an approved malware-scanning control before widening accepted file types.


## 10. Employee suggestion module implementation checkpoint — 2026-12-10
Implementation branch: `feature/employee-suggestion-system`; draft PR #46.

Delivered in code:
- Suggestion intake, tracking code, categories, team contributors and role-based privacy (employees see only their own/team suggestions; committee/finance roles see company scope).
- Committee votes with configurable quorum and majority decision; pilot owner, baseline, target and decision history.
- Configurable company policy: committee quorum, review/decision SLA, urgent-suggestion pilot requirement and reward-policy text.
- Operational and financial benefit reporting, independent FinanceManager verification, reward approval and settlement reference.
- Rollout/SOP/training evidence required before closure; scheduled 3/6/12-month effectiveness reviews.
- Secure evidence attachments: PDF/PNG/JPG/TXT allowlist, signature checks, 5-file/5-MB limits, private storage outside webroot, random storage keys, SHA-256 integrity and company/role-authorized downloads.
- Persian-calendar dates, SLA and participation KPIs, CSV export, print view, notifications and audit events.

Validation checkpoint:
- Build successful; 175/175 tests successful.
- EF model snapshot validation successful with EF Core 10.0.16; no pending model changes detected.
- Five versioned migrations exist in the feature branch. They are not applied to the operational database.
- Identity/EF package references and EF tooling upgraded to patched 10.0.16 after advisory GHSA-47j5-f64q-w7xc. The Portal server runtime must also be verified/upgraded to ASP.NET Core 10.0.16 before deployment.

Remaining hardening before production:
- Configure private storage ACL for `IIS AppPool\\SabaWorkPortal` and include the storage directory in backup/restore.
- Connect an approved malware scanner before widening accepted file types.
- Add scheduled SLA escalation notifications and a company-approved anonymous/confidential submission policy.
- Complete end-to-end QA and deployment to the only target `192.168.10.10`; no live deployment or production migration has been performed.
