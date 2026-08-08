# Implemented Features (Current)

Last updated: 2026-05-16

## Core Platform
- Multi-tenant architecture with tenant-aware middleware and data model.
- Layered solution structure: Domain, Application, Infrastructure, API, Shared UI, Web, Mobile, Worker.
- Entity Framework Core persistence with migrations and repository implementations.
- JWT-based authentication with refresh tokens.

## Authentication & Identity
- User registration and login.
- External login flow support.
- Password reset and forgot-password flows.
- Profile update support.

## Booking Management
- Create, cancel, reschedule, and status-update booking flows.
- Availability and booking retrieval queries.
- Real-time booking notifications via SignalR hub (`BookingHub`).
- Temporary hold lifecycle support.

## Calendar & Scheduling
- Blocked slot creation, listing, and deletion.
- Employee schedule management.
- Employee holidays management.
- No-show and hold cleanup automation via worker jobs.

## Client Management
- Create and update clients.
- Client notes and preference management.
- Client search, details, and booking history queries.
- Client export and reviewed-bookings support.
- Client account deletion flow.

## Employee Management
- Employee onboarding and profile updates, including core staff details and scheduling-related fields.
- Employee status lifecycle management (activate/deactivate) for operational availability control.
- Employee promotion workflows: create, update, and delete promotional offers tied to employee services.
- Employee holiday workflows: add and remove holiday periods to keep calendars and availability accurate.

## Salon & Service Management
- Salon creation and updates.
- Salon listing and profile queries.
- Service creation, updates, listing, and status toggling.
- Service categories and employee-service offer data model.

## Advanced Booking
- Waitlist entry model and dispatch job.
- Recurring booking template support.
- Queue and family-member support for advanced booking scenarios.

## Marketplace & Reviews
- Marketplace promotion models and endpoints.
- Review management endpoints and domain model.
- Client-facing salon discovery and review pages.

## Loyalty & Retention
- Loyalty wallet and referral record models.
- Loyalty endpoints and client loyalty pages.
- Retention automation worker job.

## White Label & Customization
- White-label settings domain/configuration.
- White-label endpoints.
- Localization-related white-label migration support.

## Notifications & Reporting
- Notification endpoints and notification domain model.
- Booking reminder scheduler and reminder worker job.
- Daily report worker job.
- Reporting endpoint and report summary query.

## Import & Migration
- Import session creation and tracking.
- Import file parsing.
- Confirm and rollback import flows.
- Import migration page and API endpoints.

## Admin
- Admin endpoints and moderation-related models.
- Country tax settings model/configuration.

## UI Coverage (SharedUI)
- Business portal pages: Dashboard, Bookings, Calendar, Clients, Employees, Services, Reports, Settings.
- Business feature pages: Advanced Booking, Marketplace, Reviews, Loyalty, White Label, Import Migration, Admin.
- Auth pages: Login, Register, Forgot Password, Reset Password, External Login.
- Client portal pages: Client login, dashboard, booking, salons, salon details, profile, reviews, loyalty, notifications.

## Worker / Background Jobs
- `BookingReminderJob`
- `DailyReportJob`
- `HoldCleanupJob`
- `NoShowMarkingJob`
- `RetentionAutomationJob`
- `WaitlistDispatchJob`

## Test Coverage (present)
- Unit tests for booking command handlers and booking state transitions.
- Unit tests for domain entities/value objects (client, schedule, value objects).
- Integration test project scaffold exists.
