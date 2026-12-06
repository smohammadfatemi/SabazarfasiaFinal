# Production deployment record — 2026-12-06

## Delivered

- Tenant-safe IT service-request conversations: public replies, private technician notes, requester notifications, and conversation history.
- Per-company SLA targets by ticket priority, separately configurable for first response and resolution.
- SLA evaluation and breach visibility on ticket details and in the technician queue.
- Company-admin-only SLA policy management, with tenant query filters and write-boundary enforcement.

## Verification

- GitHub PR #10 and PR #11 merged into `feature/payamgostar-crm-parity`.
- GitHub build, tenant-security tests, and EF Core model validation passed.
- Server-side Release build succeeded with 0 warnings and 0 errors.
- Server-side test suite: 103 passed, 0 failed.
- EF Core reported no pending model changes after migration generation.
- Production readiness and liveness endpoints returned HTTP 200 after deployment.

## Production database migration

The production database had a historical migration-chain mismatch: the consolidated migration `20261206120451_AddCrmOpportunitiesCampaignsAndNotes` was recorded, and its CRM tables already existed, while the repository also contained older split migration IDs for those same schemas.

Before changing migration history, the existing `CrmOpportunities`, `CrmCampaigns`, and `Notes` columns, indexes, tenant keys, and foreign keys were checked against the split migrations. The tables contained zero rows at the time of this repair. Only after those schema checks passed were the three split migration IDs recorded as already applied.

The following migrations were then successfully applied to `SabaWorkPortal`:

- `20261206125119_AddServiceRequestMessages`
- `20261206132509_AddServiceRequestSlaPolicies`

The repair SQL is preserved in `production-migration-history-repair-20261206.sql`.

## IIS deployment

- IIS site: `SabaWorkPortal`
- Binding: `192.168.10.10:8080`
- Active publish directory: `C:\\SabaWorkPortal_release_candidate_20261206_SLA`
- Previous publish directory retained for rollback: `C:\\SabaWorkPortal_release_candidate_20261206`
- Production `appsettings.json`, `web.config`, and existing `Backups` directory were preserved.

No CRM data was deleted or rewritten during this deployment.
