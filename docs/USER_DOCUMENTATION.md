# Booknova User Documentation

Last updated: 2026-05-24

## 1. What Booknova Is
Booknova is a salon operations and client booking platform with two main experiences:
- Staff Portal: For salon teams (Employee, Receptionist, Manager, Owner, Super Admin).
- Client Portal: For end customers booking appointments and managing their profile.

## 2. Access and Accounts

### 2.1 Sign in
- Open `/login`.
- Enter email and password, or use Google/Apple external login.
- If your account has the `Client` role, you are redirected to `/client-portal/dashboard`.
- Staff roles are redirected to their role home (for example `/manager/dashboard`, `/owner/dashboard`, `/employee/calendar`).

### 2.2 Password and account recovery
- Forgot password: `/forgot-password`
- Reset password: `/reset-password`
- New account registration: `/register`

### 2.3 User roles in staff portal
- Employee: daily schedule and assigned operations.
- Receptionist: appointment handling and front-desk operations.
- Salon Manager: operational management (team, services, reporting).
- Owner (TenantAdmin): full tenant-level management including white-label and imports.
- Super Admin: platform-level administration.

## 3. Client Portal Guide

### 3.1 Main navigation
- Appointments: `/client-portal/dashboard`
- Discover salons: `/client-portal/salons`
- Book: `/client-portal/book`
- Reviews: `/client-portal/reviews`
- Rewards: `/client-portal/loyalty`
- Notifications: `/client-portal/notifications`
- Profile: `/client-portal/profile`

### 3.2 Booking an appointment
1. Go to `/client-portal/book`.
2. Select salon, service, and preferred slot.
3. Confirm booking.
4. Booking appears on your dashboard.

Notes:
- Availability is real-time.
- Temporary slot holds are used to reduce double-booking conflicts.

### 3.3 Manage existing appointments
From `/client-portal/dashboard`:
- Open booking details.
- Reschedule by selecting another date/time from available slots.
- Cancel booking (with reason).
- Rebook past services.

### 3.4 Reviews
- Completed bookings can be reviewed from dashboard/review flows.
- Ratings and comments are stored and visible in review sections.

### 3.5 Loyalty and rewards
From `/client-portal/loyalty` users can:
- View points/wallet status.
- See rewards-related data and referral-related benefits (if configured for tenant).

### 3.6 Notifications
From `/client-portal/notifications` users can:
- Review booking and activity updates.
- Track reminders and operational alerts exposed to clients.

### 3.7 Profile
From `/client-portal/profile` users can:
- View account and booking history context.
- Manage personal preferences and related profile data.

## 4. Staff Portal Guide

Staff navigation is role-based; links may appear under a role prefix like `/employee`, `/manager`, `/owner`, `/superadmin`.

### 4.1 Core modules
- Dashboard: business KPIs, agenda, inbox, quick actions.
- Calendar: team calendar, booking view, blocked slots.
- Bookings: create, update, cancel, reschedule, status management.
- Clients: CRM-like client view, history, notes, preferences.
- Marketing: campaigns and outreach.

### 4.2 Team and operations modules (Manager+)
- Employees: onboarding, status, schedules, holidays, promotions.
- Services: create/update services, status toggles, pricing/duration management.
- Marketplace: salon discoverability/promotions.
- Reviews: monitor and manage review operations.
- Advanced Booking: waitlist, queue/family scenarios, recurring templates.
- Loyalty: points and retention workflows.
- Packages: package-level business offerings.
- Reports: revenue, retention, summary analytics.
- Settings: tenant/salon operational setup.

### 4.3 Owner and Super Admin modules
- White Label: branding and customization configuration.
- Import & Migration: import sessions, validation, confirm/rollback flows.
- Salon Preview: branded/public preview capability.
- Audit Log: tenant activity auditing.
- Admin (Super Admin only): moderation and platform-level controls.

### 4.4 Typical staff workflows

#### Create a booking
1. Open Dashboard or Bookings.
2. Start `New booking`.
3. Choose client, service, employee, and slot.
4. Confirm and save.

#### Reschedule or cancel
1. Open booking details.
2. Select reschedule with a new slot, or cancel with reason.
3. Confirm action.

#### Block unavailable time
1. Open Calendar.
2. Create blocked slot for employee/location.
3. Save to prevent reservations in that period.

#### Add a new employee (Manager+)
1. Open Employees.
2. Create employee record.
3. Set schedule/holidays/status.
4. Save and verify availability impact in Calendar.

#### Add a new service (Manager+)
1. Open Services.
2. Create service with duration/price.
3. Assign status and applicable details.
4. Save and validate appearance in booking flows.

## 5. Real-Time and Automation Behavior

### 5.1 Real-time updates
- Booking-related updates are pushed through SignalR (`BookingHub`).
- Users should see calendar/booking changes without full page refresh in normal conditions.

### 5.2 Automated background jobs
The platform runs operational jobs such as:
- Booking reminders
- Daily reports
- Hold cleanup
- No-show marking
- Retention automation
- Waitlist dispatch

## 6. Data, Security, and Tenant Isolation
- Authentication is JWT-based with refresh tokens.
- Data is tenant-scoped; users only access records within their tenant context.
- Tenant context is enforced server-side.

## 7. Common Issues and Fixes

### 7.1 “I cannot access a page”
- Cause: role restrictions.
- Fix: sign in with a role that has permission, or ask an owner/admin to adjust role assignments.

### 7.2 “No salons found” in staff dashboard
- Cause: account is not linked to a salon yet.
- Fix: owner/admin must create/link salon records.

### 7.3 Booking slot became unavailable
- Cause: another confirmed reservation or hold conflict.
- Fix: refresh availability and choose a different slot.

### 7.4 External login did not complete
- Cause: provider callback/session mismatch.
- Fix: retry login; if persistent, use email/password and contact admin.

### 7.5 Not receiving updates
- Cause: temporary connectivity issues.
- Fix: refresh page and verify internet/session validity.

## 8. Feature Availability Snapshot
Implemented and available in current application:
- Authentication and external login
- Multi-role staff portal
- Client portal booking and account flows
- Booking lifecycle (create/reschedule/cancel/status)
- Calendar blocking and employee schedule operations
- Client/employee/service management
- Loyalty, reviews, marketplace, advanced booking
- Reports, notifications, import/migration, white-label, admin/audit

Mobile MAUI app exists in repository but is not the primary completed user experience yet compared to web/shared UI.

## 9. Quick Route Reference

### Public/Auth
- `/login`
- `/register`
- `/forgot-password`
- `/reset-password`
- `/external-login`

### Client portal
- `/client-portal/dashboard`
- `/client-portal/book`
- `/client-portal/salons`
- `/client-portal/salon/{slug}`
- `/client-portal/reviews`
- `/client-portal/loyalty`
- `/client-portal/notifications`
- `/client-portal/profile`

### Staff portal (examples)
- `/employee/calendar`
- `/receptionist/bookings`
- `/manager/dashboard`
- `/owner/settings`
- `/superadmin/admin`

## 10. Support Handoff Checklist (for salon admins)
When onboarding staff or clients, share:
1. Correct login URL.
2. Their role and what modules they should use.
3. Basic booking/reschedule/cancel workflow.
4. Escalation path for permission problems.
5. Data policy and tenant boundary expectations.
