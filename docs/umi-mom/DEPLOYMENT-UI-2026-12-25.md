# UMI-MOM UI deployment record — 2026-12-25

## Scope

The Angular UI built from the approved desktop reference package was deployed to the active Portal release. This was a **UI-only** deployment. The UMI-MOM API binaries, IIS application-pool configuration, and databases were not replaced or migrated in this operation.

## Active deployment

- Portal IIS physical root: `C:\\SabaWorkPortal_Releases\\20261224-umi-auth-returnurl`
- Active UI directory: `wwwroot\\UMIMOM\\app`
- User-facing path: `/UMIMOM/app/index.html`
- Angular production build: `main-YXRTH5PO.js`
- Stylesheet: `styles-KDHDJO5Y.css`
- Build output: 10 files, including Persian font files and the industrial login background.
- Rollback copy: `E:\\SabaWorkPortal_Backups\\UMIMOM-UI-live-before-20261225-130702\\app`

## Integrity and smoke checks

- Angular production build completed successfully.
- All 10 deployed output files were SHA-256 compared with the build output.
- Live HTTP returned 200 for the index, main bundle, stylesheet, industrial background, and both Vazirmatn font files.
- Live main bundle SHA-256: `F40791584F7633C278CA5A829663011D296225D7C380813B12B49491D6CDAD2E`
- Live index SHA-256: `BB5E07AC7DCD5A80420CCF8914B203B094EF07E596FE3A4A2AFD4B8C4A85442F`
- Live stylesheet SHA-256: `C126F9B67BC0BC1BB61403247AEB378F18B1BAB3BDFBF8BE1817E79AA30C206E`
- Browser acceptance: the production-planning page opened from the Machines menu; its URL changed to `?mode=connected&page=menu%2Fmachines%2F0%2Fplanning`; reopening that exact URL restored the same page.
- API health endpoint returned HTTP 200. Anonymous intelligence-readiness returned HTTP 401, consistent with the authorization boundary.
- .NET API regression suite: 119 passed, 0 failed, 0 skipped.
- No production database writes, schema migrations, or synthetic alert ingestion were performed.

## Explicitly not included

The API was **not** deployed. The reference release manifest still marks industrial approval and plant-data validation as pending; connected-session acceptance and source provenance are not fully closed. The currently installed API health response reports `dataMode=independent`; this remains a separate backend configuration/provenance gate and must not be interpreted as proof that the connected-mode data boundary is production-approved.

The desktop reference package is not a Git working tree. This record documents the verified UI deployment; full source synchronization and a reproducible repository build remain follow-up work. Do not treat this UI-only deployment as a complete UMI-MOM release.
