# Saba Zarf Asia Work Portal — PM & IT Service Desk Scope

## Core direction
Evolve the current Windows backup utility into a separate, secure, self-hosted company portal. Preserve the existing desktop backup utility; do not falsely present it as a multi-user server product. The web portal is the target for multi-user work, while backup integration can remain a companion module.

## Authentication and access
- Individual username/password accounts; password hashing with ASP.NET Core Identity defaults (never plaintext).
- Administrator-managed users, activation/deactivation, password reset/temporary password, session revocation.
- Roles and granular module permissions: Admin, IT, Manager, Employee; permissions configurable per module and (where supported) per action.
- Audit log for security-sensitive changes.
- Optional internal-only access initially; TLS/HTTPS required for credentials.

## PM / Project Management
- Projects with title, description, project owner/manager, team members, start/end dates, status, priority, progress.
- Project task lists: assignee, creator, due date, priority, status, dependencies, checklist, attachments, comments and activity history.
- Kanban board (Backlog, To Do, In Progress, Blocked, Review, Done), list view and calendar view.
- Milestones, overdue indicators, filters/search, project dashboard, notifications.
- Permission checks for project membership and visibility.

## IT Service Desk (computer-services requests)
- Employee portal to submit IT requests: category, subject, description, urgency, location/department, affected device/asset, attachments, preferred contact.
- Ticket ID, submission confirmation, requester view of own requests and status/history.
- Workflow: New → Triage → Assigned → In Progress → Waiting for User/Vendor → Resolved → Closed; reopen policy.
- IT team queue with assignment, SLA/target times, priorities, internal notes vs requester-visible replies, status changes, resolution summary and time tracking.
- Categories: computer/laptop, printer, network/internet, software/access, account/password, email, hardware, other.
- Notifications by in-app and email (SMTP configurable); do not expose internal notes.
- Admin controls: enable/disable modules, request categories, priorities, SLA rules, roles, and user visibility.
- Metrics: open/overdue tickets, average response/resolution time, workload by technician, requests by category.

## Workplace tools
- Notes, reminders with configurable notification sounds, daily repeat, contacts, calendar/appointments, task list.
- Personal items private by default; sharing must be explicit and permission-controlled.

## Server deployment target
- ASP.NET Core web application, SQL database (SQL Server preferred to align with common Windows/enterprise environments; deployment choice to confirm), web UI usable on PC/mobile, internal DNS alias such as office.vip-chef.local.
- Docker or Windows service/IIS deployment evaluated; secure backups, restore testing, updates and monitoring.
- Do not claim server hosting, multi-user access, or email notifications until implemented and tested end-to-end.

## Acceptance tests before release
- Login, logout, reset password and permissions tested with separate user accounts.
- Employee cannot see other employees' tickets/private notes or admin functions.
- Ticket creation, assignment, replies, status changes, attachments, notifications and audit history tested.
- PM project membership, task assignment, due dates, Kanban transitions and permissions tested.
- Admin module toggles enforced server-side (not only hidden UI).
- Database backup and restore tested.
