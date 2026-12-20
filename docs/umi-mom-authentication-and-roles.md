# Standalone identity, roles and request protection

## Independent identity store
- UMI-MOM uses ASP.NET Core Identity in its own SQLite database; no Portal Active Directory, Portal user table or external identity provider is required to start.
- No public self-registration endpoint is mapped.
- The initial Admin is created from host environment variables UMIMOM_BOOTSTRAP_ADMIN_USER and UMIMOM_BOOTSTRAP_ADMIN_PASSWORD.
- Bootstrap creates the Admin only when the username does not exist. It never resets an existing password.
- Password policy: minimum 14 characters, uppercase, lowercase, digit and non-alphanumeric; lockout after five failed attempts for 15 minutes.
- Roles: Admin, DataAdmin, Analyst, Planner, Approver, Viewer.
- Admin-only user creation is available through the auth API. Connector profiles/tests/imports require Admin or DataAdmin.

## Session and request protections
- HttpOnly application cookie, SameSite Strict, Secure when the request is HTTPS, eight-hour sliding session.
- Antiforgery cookie and request token are issued by GET /api/auth/csrf.
- Every authenticated state-changing API request requires the X-XSRF-TOKEN header.
- The Angular client retrieves the request token and refreshes it after login/logout because antiforgery tokens are bound to the current identity.
- All /api/umi-mom endpoints except health require an authenticated user.
- Connector endpoints require Admin or DataAdmin.
- Public endpoints are limited to health, CSRF token issuance and login. There is no public register endpoint.

## Remaining production controls
- MFA, password reset/recovery, email verification, detailed module-by-module permission matrix, user-management UI, audit log for user/role changes, rate limiting, secret-store integration, HTTPS/reverse-proxy hardening and independent security review remain.
- The product binds to loopback by default and must not be exposed to untrusted networks until the remaining controls are complete.

## Security audit trail
- The standalone SQLite database stores append-only security events for successful and failed login attempts, logout, and administrator-created users.
- Events include UTC timestamp, event type, target identity where known, success/failure, remote address, user-agent and non-secret diagnostic details.
- Passwords, password hashes, cookies, antiforgery tokens, connector credentials and reset tokens are never written to the audit event.
- GET /api/auth/audit?take=100 is Admin-only; the limit is clamped to 1â€“500 rows.
- Audit rows are protected from update/delete through the DbContext save boundary. Database administrators remain responsible for protecting database files and backups.
- API cookie challenges return HTTP 401/403 rather than browser redirects.

## دو حالت احراز هویت و پایگاه داده

- **حالت مستقل:** درخواست با سرآیند X-UMI-Data-Mode: independent به پایگاه داده اختصاصی محصول (UMIMOM_DATA_DIR/umi-mom.db) و حساب‌های محلی ASP.NET Identity متصل می‌شود. هیچ شناسه کاربر یا شرکت از پورتال لازم نیست.
- **اتصال سازمانی:** درخواست با سرآیند X-UMI-Data-Mode: connected فقط از درگاه حلقه‌بسته پورتال و با هویت، شرکت و نقش‌های تأییدشده پورتال پذیرفته می‌شود؛ داده‌ها در پایگاه مستقل همان شرکت ذخیره می‌شوند.
- نبودن سرآیند حالت، به‌صورت امن معادل حالت مستقل است؛ انتخاب صریح اتصال سازمانی لازم است.
- کلیدهای حفاظت داده و فایل پایگاه مستقل خارج از پوشه انتشار نگهداری می‌شوند.
