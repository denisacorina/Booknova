**Features Inventory**

This file is a consolidated, code-driven inventory of features present in the repository, gaps found by static audit, and high-priority fixes.

**Implemented Features:**
- **Core platform:** Multi-tenant architecture, Domain/Application/Infrastructure/API/SharedUI/Web/Worker layering.
- **Persistence & infra:** EF Core/Postgres with migrations, tenant-scoped repositories and global query filters, Redis temporary holds, Hangfire worker jobs.
- **Authentication & Identity:** JWT + refresh tokens, registration, login, external login (Google/Apple), forgot/reset password, profile update, tenant-aware auth.
- **Booking:** Create, cancel, reschedule, status updates, availability queries, overlap validation, temporary holds, recurring templates, group bookings, queue/waitlist, family-member bookings.
- **Realtime:** SignalR BookingHub for tenant-scoped notifications.
- **Calendar & Scheduling:** Blocked slots (create/list/delete), employee working hours, schedule editor, employee holidays, no-show and hold cleanup automation.
- **Clients:** Client create/update, notes/preferences, search, booking history, export, account deletion, family-member management.
- **Employees:** Onboard/profile, activate/deactivate, schedule editor, holiday workflows, promotion/offers tied to employee services.
- **Salons & Services:** Salon CRUD, locations and coordinates, offers, service CRUD, categories, set service status.
- **Advanced Booking:** Recurring templates, waitlist/queue dispatch job, group bookings, family-member flows.
- **Marketplace & Reviews:** Marketplace promotions, salon discovery, review model and endpoints.
- **Loyalty & Referrals:** Loyalty wallet, redeem points, referral creation, retention automation job.
- **Notifications & Reporting:** Notification endpoints, booking reminders, daily reports, reporting endpoints and dashboard views.
- **Import & Migration:** Import sessions, file parsing, confirm/rollback flows, import migration endpoints/UI.
- **White-label & Customization:** White-label settings endpoints, options, localization/branding support.
- **Admin & Audit:** Admin dashboard, tenant moderation, country/tax settings, audit log endpoints.
- **Subscriptions & Packages:** Subscription and package endpoints.
- **Campaigns & Marketing:** Campaign endpoints and promotional models.
- **Validation & Pipeline:** MediatR validation behavior present; many AbstractValidator<> validators for commands.
- **Worker jobs & Tests:** BookingReminderJob, DailyReportJob, HoldCleanupJob, NoShowMarkingJob, RetentionAutomationJob, WaitlistDispatchJob; unit tests for booking/domain slices and an integration test scaffold.

**API Endpoint Coverage (selected):**
- **Auth:** /api/auth/register, /api/auth/login, /api/auth/refresh, /api/auth/external/{provider}, /api/auth/forgot-password, /api/auth/reset-password, PATCH /api/auth/me
- **Salons:** /api/salons, /api/salons/search, /api/salons/{id}, /api/salons/{id}/offers, locations/working-hours endpoints
- **Services:** /api/services, /api/services/{id}, /api/services/{id}/status
- **Bookings:** /api/bookings (create/status/reschedule), /api/bookings/available-slots, /api/bookings/group, /api/bookings/recurring, /api/bookings/waitlist, /api/bookings/queue
- **Advanced Booking:** /api/advanced-booking/* (group, recurring, waitlist, queue, family-members)
- **Marketplace/Reviews/Loyalty/Reports/Import/Admin/WhiteLabel/Subcriptions/Packages:** corresponding endpoints under /api

**UI Coverage (SharedUI / Web):**
- Business: Dashboard, Bookings, Calendar, Clients, Employees, Services, Reports, Settings, Advanced Booking, Marketplace, Reviews, Loyalty, Import Migration, Admin.
- Auth & Client portal: Login, Register, ExternalLogin, ForgotPassword, ResetPassword, ClientLogin, ClientDashboard, ClientBook, ClientProfile, ClientLoyalty, ClientNotifications, ClientSalons, ClientSalonDetails, ClientReviews.

**Known Gaps / Not Implemented:**
- **MAUI Mobile app:** Mobile phase pending (MAUI app not implemented).  
- **API client error propagation:** BooknovaApiClient helper methods drop ProblemDetails on non-2xx responses (server error details are not surfaced to UI).  
- **Register UI bug:** `BooknovaApiClient.RegisterAsync` posts to `/api/auth5` instead of `/api/auth/register` (registration fails from UI).  
- **Quick booking failure handling:** Quick booking actions (`QuickConfirmAsync`, `QuickCompleteAsync`) can fail silently (no user feedback).  
- **Validators:** Some update commands were flagged missing validators (audit specifically noted `UpdateClientCommand`); `UpdateServiceCommandValidator` exists in code but cross-checking all update validators is recommended.  
- **Consent persistence:** `SaveConsentsAsync` currently shows success without calling backend/persisting consents.  
- **Generic UI error messages:** Many dialogs show generic messages because API `ProblemDetails` are not parsed and shown.

**High-priority Fixes (recommended):**
- Fix `BooknovaApiClient.RegisterAsync` to POST to `/api/auth/register`.  
- Update API client helpers to deserialize and return `ProblemDetails` on non-2xx responses so the UI can show meaningful errors.  
- Add failure-handling branches (snackbar/alert) for quick actions (e.g., quick booking row actions).  
- Add missing validators (e.g., `UpdateClientCommand`), or confirm validator coverage for update commands.  
- Wire `SaveConsentsAsync` to a backend endpoint or change the UX to indicate it is not yet persisted.

**Next Steps / Options**
- Export this inventory to CSV for tracking or open a follow-up PR to fix high-priority issues.  
- Run a code sweep to map each endpoint to UI route and add per-endpoint test coverage where missing.

**Sources**
- [IMPLEMENTED_FEATURES.md](IMPLEMENTED_FEATURES.md)
- [COMPLETED_WORK_CHECKLIST.md](COMPLETED_WORK_CHECKLIST.md)
- [CURRENT_IMPLEMENTATION.md](CURRENT_IMPLEMENTATION.md)
- [FULL_APP_UI_API_VALIDATION_AUDIT.md](FULL_APP_UI_API_VALIDATION_AUDIT.md)

_Generated: 2026-05-24 — consolidated from repository endpoints, SharedUI pages, and application command/validator scan._
