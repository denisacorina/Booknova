# Detailed Use-Case Flows — Booknova

This file documents the implemented use-case flows across modules, listing steps (UI → API → Application → Repository → Domain → side effects) and verification/known-gap notes for each flow. Use this as the canonical debugging reference when tracing incomplete or buggy flows.

---

## Summary
- Scope: current implemented backend + SharedUI (Web). MAUI mobile excluded.
- Source files to cross-check: `src/Booknova.Api/Endpoints/*`, `src/Booknova.SharedUI/Pages/**/*`, `src/Booknova.Application/**/*`, `src/Booknova.Domain/**/*`, `src/Booknova.Infrastructure/Persistence/**/*`.

---

## Booking Flows

### A. Create Booking (Client or Salon)
- Actors: Client (or Salon staff), System
- Preconditions: Tenant selected; salon and service available; client provides details or is logged in
- UI: `ClientBook.razor` / `NewBookingDialog.razor`
  - Steps: select salon → choose service → choose employee (optional) → choose date → list available slots → pick slot → confirm booking
- API: `POST /api/bookings` (CreateBookingCommand)
- Application:
  1. Validate request via validator
  2. Run availability algorithm (`GetAvailableSlotsQuery` earlier calls)
  3. Check overlap via `IBookingRepository.HasOverlapAsync`
  4. Construct `Booking` aggregate and `BookingSlot` entries
  5. Add domain event `BookingCreated`
- Repository: `BookingRepository.Add(booking)` + `UnitOfWork.SaveChangesAsync()`
- Side effects:
  - Create TemporaryHold in Redis (10-minute TTL) for the slot
  - Publish `BookingCreated` via IPublisher → handled to notify BookingHub and enqueue background tasks
- Verification / Known gaps:
  - Confirm whether booking is persisted immediately or staged until payment/confirmation; check Worker cleanup of expired temporary holds.
  - Race conditions: parallel booking attempts for the same slot must be protected (transactional checks and DB unique constraints).

### B. Confirm / Complete / Cancel Booking
- Actors: Client, Staff, Worker
- Preconditions: Booking exists, correct state transitions
- UI: BookingDetailsDialog, admin actions
- API: `POST /api/bookings/{id}/status` or `DELETE /api/bookings/{id}`
- Application:
  1. Load booking aggregate
  2. Validate transition (domain rule)
  3. Apply state change method (e.g., `Cancel(reason)`)
  4. Raise appropriate domain event
- Side effects: SignalR notifications; email/SMS via notification service; adjust Hangfire scheduled jobs
- Verification / Known gaps: Ensure status transition validation covers all invalid states (e.g., can't Confirm a Completed booking). Verify notifications are sent once and are idempotent.

### C. Reschedule
- Actors: Client, Staff
- Preconditions: Booking reschedulable
- UI: Calendar drag/drop or reschedule dialog
- API: `POST /api/bookings/{id}/reschedule` (or `PATCH`)
- Application:
  1. Validate new slot availability
  2. Modify Booking and BookingSlot times
  3. Raise `BookingRescheduled` domain event
- Side effects: SignalR notify; update temporary holds
- Verification / Known gaps: Confirm drag-drop publishes `AppointmentMoved` and the UI re-synchronizes correctly on SignalR reconnection.

---

## Temporary Hold Lifecycle
- Purpose: prevent double-booking during booking flow
- Flow:
  - App creates Redis hold key when booking flow reserves a slot
  - TTL (10m) expires automatically
  - Worker job reconciles expired holds and cancels orphaned bookings
- Verification / Known gaps:
  - Confirm implementation: check `Infrastructure/Services` + Worker for a `TemporaryHoldCleanup` job. If absent, expired holds may leave stale availability.

---

## Salon Management

### Create / Update Salon
- Actors: Tenant admin
- UI: `Settings.razor`, Salon pages
- API: `POST /api/salons`, `PATCH /api/salons/{id}`
- Application: validate, create/update `Salon` aggregate, optionally seed default locations/schedules
- Side effects: none critical; `SalonCreated` domain event
- Verification / Known gaps: Ensure owned types (Phone, Email) are mapped in EF config and validation prevents invalid contact data.

---

## Employee Management & Scheduling
- UI: `Employees.razor` + schedule editor
- API: `POST /api/employees`, schedule endpoints
- Flow: create employee → add schedules → validate breaks and holiday constraints
- Verification / Known gaps: Check that schedule updates are atomic and that timezone/DateOnly handling is consistent between UI and server.

---

## Services
- UI: `Services.razor`, NewServiceDialog
- API: CRUD endpoints under `ServiceEndpoints`
- Flow: create service → compute total duration (duration + buffer) → availability uses total duration
- Verification / Known gaps: Ensure `TotalDuration` is used everywhere slot-generation is performed; verify deletion doesn't orphan bookings.

---

## Clients
- UI: `Clients.razor`, `ClientPortal/*`
- API: `POST /api/clients`, `GET /api/clients`, `GET /api/clients/search?q=`
- Flow: create/search clients → link to bookings
- Verification / Known gaps: Confirm deduplication logic by email/phone and mapping between `Client` and `AppUser` (if client login creates an identity user).

---

## Identity / Auth
- UI: `Login.razor`, `Register.razor`, external login flows
- API: `/api/auth/*`
- Flow: register/login → issue JWT + refresh token; store refresh token in DB; support Google/Apple via External cookie
- Verification / Known gaps: Validate refresh token revocation; ensure external login maps to tenant context.

---

## Calendar
- UI: `Calendar.razor` renders week/day views
- API: bookings calendar endpoints + `/hubs/bookings` for realtime
- Flow: on booking domain events publish to hub → clients receive updates
- Verification / Known gaps: Validate hub group join/leave logic and reconnection behavior.

---

## Reports / Background Jobs
- Worker: Hangfire jobs configured; Worker handles reminders, no-show marking, temporary hold cleanup, daily report
- Verification / Known gaps: Confirm jobs are registered and Worker host is run in deployment; check that long-running jobs have proper error handling and retries configured.

---

## Marketplace, Reviews, Loyalty, WhiteLabel, AdvancedBooking
- These slices have UI pages and endpoints; flows follow the standard Command/Query → Handler → Repository → Event pattern.
- Verification / Known gaps: Specific integrations (payments, moderation, redemption) require targeted tests; check each slice's `Endpoints/` and `Application/` folders for missing validators or handler TODOs.

---

## Next Steps (recommended immediate actions)
1. Authoritative cross-check: enumerate `Endpoints/*` and `Pages/**/*` to build a per-flow status table (Complete / Partial / Missing). I can do this now and produce a CSV/markdown table.
2. For flows you know are buggy, point me to one or more representative flow IDs and I will trace handlers, validators, and repositories to find root causes.
3. Optionally: run unit/integration tests for targeted flows (if you want me to execute tests locally, I can attempt to run the test project).

---

_Last updated: 2026-05-13 — detailed flows generated from repository structure; verification notes indicate where to inspect code and run tests._
