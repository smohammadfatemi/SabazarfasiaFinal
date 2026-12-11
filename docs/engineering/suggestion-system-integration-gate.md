# Employee Suggestion System — Integration Gate

**Target:** `upgrade-v2-persian-multisource`  
**Reference:** `docs/engineering/industrial-engineering-execution-baseline.md` (mandatory section E)  
**Source implementation under review:** `feature/employee-suggestion-system`, Draft PR #46  
**Status:** Integration assessment only; not deployed and no production migration executed.

## Decision

Do not merge PR #46 wholesale and do not copy its current `PortalDbContext.cs`, `Program.cs`, or migration snapshot onto the target branch. The feature branch contains substantial unrelated portal work and its persistence model has diverged from the target branch. Port the suggestion module as a controlled vertical slice.

## Verified target/source differences

1. The target branch has no `SuggestionModels.cs`, `SuggestionWorkflow.cs`, suggestion page, suggestion attachment service, suggestion DbSets, or suggestion migration. The target `PortalDbContext` is materially smaller than the feature branch version.
2. The target tenant-write boundary explicitly allowlists tenant-owned CLR types. Adding suggestion entities requires adding every suggestion aggregate/child type to that boundary, adding fail-closed query filters, and applying tenant concurrency protection consistently.
3. The feature branch maps suggestion records with company-scoped composite alternate keys and composite foreign keys. Its write-boundary implementation has a special pre-tracking company assignment rule for `EmployeeSuggestion`. Do not transplant only the models or the migration: the entity mapping, tenant stamping rule, child records, and relationship constraints must move together.
4. The feature branch adds seven suggestion-related DbSets and mapping for policy, suggestions, events, contributors, committee votes, attachments, and effectiveness reviews. The five feature-branch migrations and its model snapshot are based on a different overall model. They must be regenerated against the target branch after the complete model port; never copy the feature snapshot over the target snapshot.
5. The target project already references .NET/EF Core 10.0.16. Preserve those patched package versions; do not downgrade them to the feature branch's older package versions.

## Required implementation sequence

- [ ] Port suggestion domain models and lifecycle service only after checking naming and namespace collisions.
- [ ] Add complete EF mapping: company-scoped alternate keys, composite foreign keys, indexes, check constraints, row-version concurrency, and restrictive/cascade delete rules as appropriate.
- [ ] Extend tenant query filters, concurrency tokens, and the tenant-write allowlist for every suggestion entity. Add tests for no-company fail-closed reads/writes and cross-company update/delete attempts for the aggregate and each child type.
- [ ] Port the Razor Page and navigation/permission integration. Verify that employees can see only their own or contributed suggestions; committee and finance scopes must be explicit and tested.
- [ ] Enforce separation of duties for benefit verification and reward approval. The current feature handlers authorize by role but do not visibly require the verifier/approver to differ from the person who submitted the benefit or performed the preceding approval. Define the company policy and enforce it server-side.
- [ ] Keep benefit verification distinct from reward approval and payment confirmation. Payment confirmation records an external settlement reference; it must not imply that the portal executes payroll.
- [ ] Port attachment storage only with private storage outside webroot, strict file-content validation, SHA-256 integrity checks, per-company authorization, cleanup on transaction failure, and verified IIS ACL/backup/antimalware controls before uploads are enabled on Portal.
- [ ] Regenerate migrations and model snapshot from the target branch's complete model. Review SQL for tenant keys, foreign keys, indexes, constraints, and destructive operations.
- [ ] Run the full test suite, EF model/snapshot validation, and CI on the integration branch. Do not apply migrations to the live Portal database until a reviewed backup/restore and deployment plan is approved.
- [ ] Complete the remaining baseline requirements: committee meeting/decision traceability, implementation task linkage, measured baseline/target evidence, KPI definitions, Persian date presentation, SLA escalation/notifications, export/print, and 3/6/12-month effectiveness reviews.

## Current verified boundary

PR #46 reports a successful CI run on its own feature-branch commit, but that result does not validate the target branch integration. No build or test result is claimed for this documentation-only assessment. No server deployment or production database change was performed.
