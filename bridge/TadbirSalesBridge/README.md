# Tadbir Sales Bridge (read-only)

A small HTTPS API hosted on the Tadbir server. It reads the live ASABACOLL database and returns JSON; it does not import, cache, or write source data.

## Security contract
- Dedicated Windows service identity with SQL db_datareader only; no db_datawriter, db_owner, sysadmin, DDL, or object write permissions.
- HTTPS listener on TCP 8443 with a valid, trusted certificate when configured. Temporary HTTP on TCP 8085 is explicitly gated and private-network only.
- API key in X-Saba-Bridge-Key is supported. While TLS is pending, the bridge also accepts the exact Portal source IP 192.168.10.10; the Windows firewall allows TCP 8085 from that IP only.
- Firewall permits TCP 8443 only from the Portal server.
- SQL connection is local to Tadbir and uses ApplicationIntent=ReadOnly.
- API verifies database name and rejects a SQL identity with write/admin permissions before every query.
- Endpoints are GET-only and select from a fixed allow-list of sales tables.

## Endpoints
- GET /health
- GET /api/v1/sales/customers
- GET /api/v1/sales/products
- GET /api/v1/sales/orders
- GET /api/v1/sales/invoices
- GET /api/v1/sales/shipments
- GET /api/v1/sales/receipts
- GET /api/v1/sales/contracts
- GET /api/v1/sales/price-lists
- GET /api/v1/sales/discounts
- GET /api/v1/sales/settlements
- GET /api/v1/sales/returns
- GET /api/v1/sales/installments
- GET /api/v1/sales/contract-items
- GET /api/v1/sales/extra-costs
- GET /api/v1/sales/tax-info
- GET /api/v1/sales/invoice-items
- GET /api/v1/sales/shipment-items
- GET /api/v1/sales/order-invoice-links
- GET /api/v1/sales/order-history
- GET /api/v1/sales/summary
- GET /api/v1/sales/balances
- GET /api/v1/sales/checks
- GET /api/v1/sales/receipt-lines
- GET /api/v1/sales/customer-discounts
- GET /api/v1/sales/stock-orders

All sales endpoints accept fiscalPeriodId (default 21), q, page, and pageSize (1–200).

## Required deployment settings
- TADBIR_BRIDGE_API_KEY: random secret of at least 32 characters.
- TADBIR_BRIDGE_SQL: local SQL connection string for a dedicated read-only Windows identity.
- TADBIR_BRIDGE_CERT: path to a PFX certificate with the Tadbir host name/IP in SAN (required when temporary HTTP is disabled).
- TADBIR_BRIDGE_CERT_PASSWORD: PFX password.\n- TADBIR_BRIDGE_ALLOW_HTTP=true only for the temporary internal HTTP period; remove it after installing the trusted certificate.

Do not deploy until the expired CN=SabaTadbir certificate has been replaced and trusted by the Portal server.
