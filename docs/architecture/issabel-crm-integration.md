# Issabel / Asterisk to SabaWorkPortal CRM integration

## Goal

Integrate the existing office PBX into the existing CRM customer record. The PBX remains the telephony system of record for SIP registration, extensions, routing, queues and recordings. SabaWorkPortal stores an indexed, tenant-scoped call history and links calls to CRM customers; it does not replace Issabel or create a second dialer/PBX.

## Confirmed environment facts

- The office VoIP platform identified in the prior network review is Issabel.
- Grandstream endpoints and a Fanvil endpoint were detected on the office LAN.
- Prior scans reported Issabel-related web interfaces at `192.168.10.11` and `192.168.10.31`. The active PBX address and whether these are separate instances, an old VM, or management interfaces must be confirmed before connection.
- SIP trunk/provider, extension map, CDR backend, recording storage, API availability and PBX version are not yet confirmed.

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

The EF Core migration for this new entity must be generated and validated before deploying. The actual Issabel connector/ingestion job remains pending discovery of the active PBX endpoint, version, CDR source and read-only access method.
