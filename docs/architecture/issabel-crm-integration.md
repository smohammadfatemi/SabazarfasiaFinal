# Issabel / Asterisk to SabaWorkPortal CRM integration

## Goal

Integrate the existing office PBX into the existing CRM customer record. The PBX remains the telephony system of record for SIP registration, extensions, routing, queues and recordings. SabaWorkPortal stores an indexed, tenant-scoped call history and links calls to CRM customers; it does not replace Issabel or create a second dialer/PBX.

## Confirmed environment facts

- The office VoIP platform identified in the prior network review is Issabel.
- Grandstream endpoints and a Fanvil endpoint were detected on the office LAN.
- The user confirmed the active Issabel web panel is reachable at `192.168.10.11`.
- The CDR Report is available in the Issabel web panel and its Download menu offers CSV.
- A read-only probe from the development PC found TCP 80/443 reachable; 3306, 5038 and 8088 were closed or filtered. The HTTPS probe encountered a certificate trust error; certificate validation must not be bypassed.
- PBX version, exact CSV byte layout, CDR backend, API availability and recording storage path remain unconfirmed.

## Integration design

1. **Read-only PBX access.** Prefer Issabel/Asterisk CDR export or a read-only database/API account. Do not write to PBX tables or alter dialplan, SIP settings, trunks, queues or extensions as part of CRM integration.
2. **Idempotent ingestion.** Each call is identified by PBX provider plus the stable external call identifier (for example, the Asterisk linked call identifier). Re-importing the same CDR must update/skip the existing record rather than duplicate it.
3. **Customer matching.** Normalize caller/called numbers to a canonical digits-only representation, then match against CRM phone numbers. If multiple customers match, leave the call unassigned for an authorized user to link; never guess.
4. **Tenant isolation.** Call records carry CompanyId, are filtered by the active company, and use the same fail-closed write boundary as CRM records. A call may link only to a customer in the same company.
5. **Recordings remain on Issabel.** Store only a recording reference/unique filename or protected PBX link, not a second copy of the audio. Playback must be authorized and must not expose PBX credentials or unrestricted filesystem paths.
6. **CRM experience.** Display recent calls on the existing customer profile beside manually entered activities. Keep the existing internal messenger and correspondence features separate; do not create another contact database or another call-history application.
7. **Security and operations.** Use a dedicated read-only PBX account, secret values in server-side configuration, TLS or a restricted management VLAN, audit ingestion runs, and avoid exposing CDR database ports to the public internet.

## Current code work

The CRM now includes a tenant-scoped `VoipCall` entity, unique provider/external-call key, company/customer/time index, optional same-company customer link, and a call-history panel on the existing CRM customer page. Recording media is not copied into the portal.

The EF Core migration for this new entity must be generated and validated before deploying. A defensive CSV parser and authenticated, tenant-checked preview page have been added. The preview preserves call identifiers and telephone numbers as text, detects UTF-8/Windows-1256, reports duplicate/invalid identifiers, and does not write to the database. It deliberately does not merge Asterisk call legs. Actual import/persistence and scheduled CDR ingestion remain pending validation against a raw CSV export and confirmation of the correct call/linkedid grouping semantics.


## CSV preview and confirmed import

- The CRM import page parses an uploaded CDR CSV and shows a non-persistent preview first.
- Preview bytes are held in short-lived in-memory storage (15 minutes), keyed by a random token and company ID. The import POST must present that token under the same active company; the token is consumed on use.
- The user must explicitly confirm import and provide the PBX time-zone ID (for example `Asia/Tehran`). The time-zone must be verified against the actual Issabel host before importing; timestamps are converted to UTC.
- Existing call IDs are checked per company/provider in batches. The unique database index remains the final idempotency guard. Customer association occurs only when caller/called normalized phone values resolve to exactly one CRM customer; ambiguous or unmatched calls remain unlinked.
- Recording media is not copied. Only a basename reference is retained. Asterisk CDR legs remain separate rows; no `linkedid` aggregation is attempted because that field is absent from the confirmed export headers.
- This upload workflow is manual. It does not open PBX database, AMI, or ARI ports and does not create a scheduled PBX connector.
