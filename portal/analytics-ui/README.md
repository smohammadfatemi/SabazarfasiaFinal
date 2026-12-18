# Angular analytics workspace

This is the shared Angular 20 + Chart.js visualization engine for the Saba Work Portal.
It builds directly into `portal/SabaWorkPortal/wwwroot/analytics` and is hosted by the authenticated Razor Pages.

Build with Node 22 LTS:
```powershell
npm install
npm run build
```

The Razor page supplies a company-scoped JSON snapshot in `#portal-analytics-data`.
Do not add database credentials or query the database from the browser. Refreshes and authorization remain server-side.
