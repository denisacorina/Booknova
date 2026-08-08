# Booknova — Refactoring & Feature Completion Plan

Generated: 2026-05-24  
Scope: Booking backend, advanced booking execution, UI/UX polish, new features  
Structure: Phased by priority — each phase is independently shippable

---

## Phase 1 — Critical Backend Bugs

These are correctness issues that silently break the booking flow in production today.

### 1.1 Timezone bug in GetAvailableSlotsQueryHandler

**File:** `src/Booknova.Application/Bookings/Queries/GetAvailableSlots/GetAvailableSlotsQueryHandler.cs` ~line 50  
**Problem:** Uses `DateTime.Now` to filter out past slots. If the server runs in a different timezone than the client (or UTC), past slots appear available and future slots get hidden incorrectly.  
**Fix:**
- Store all booking/slot datetimes as UTC in the database.
- In the handler, compare against `DateTime.UtcNow` when filtering past time slots.
- In UI display, convert UTC → salon's local timezone using the salon's `TimeZoneId` field (add this to the Salon entity if not present).
- Apply the same UTC-first rule across `TemporaryHold.ExpiresAt`, `BlockedSlot`, and `EmployeeSchedule` comparisons.

### 1.2 Missing BookingRescheduled event handler

**File:** `src/Booknova.Application/Bookings/EventHandlers/` (handler does not exist)  
**Problem:** `RescheduleBookingCommandHandler` raises a `BookingRescheduled` domain event but nothing consumes it — no email is sent, no SignalR push fires, no audit is recorded.  
**Fix:**
- Create `BookingRescheduledHandler : INotificationHandler<BookingRescheduled>`.
- Send a rescheduling confirmation email to the client (include old time, new time, employee, services).
- Push a `BookingRescheduled` SignalR message to the `BookingHub` so the calendar updates in real time.
- Match structure of `BookingCreatedHandler` and `BookingCancelledHandler`.

### 1.3 Reschedule doesn't revalidate service pricing or promotions

**File:** `src/Booknova.Application/Bookings/Commands/RescheduleBooking/RescheduleBookingCommandHandler.cs`  
**Problem:** When a booking moves to a new date/time, any active employee promotion may no longer apply (or a new one may now apply). The handler only checks slot conflicts — it does not recalculate price.  
**Fix:**
- After confirming the new slot is free, re-fetch the employee's promotions for the new date.
- Recalculate `BookingSlot.ActualPrice` using the same promotion logic as `CreateBookingCommandHandler`.
- Update slots and return the recalculated total in the response so the UI can show the price difference.

### 1.4 GetAvailableSlots ignores active ClientPackage reservations

**File:** `src/Booknova.Application/Bookings/Queries/GetAvailableSlots/GetAvailableSlotsQueryHandler.cs`  
**Problem:** Slots occupied by a reserved (but not yet confirmed) package session are not excluded from the available slots calculation.  
**Fix:**
- Inject `IClientPackageRepository` into the handler.
- When calculating busy intervals, include reserved sessions from active client packages for the same employee/date.

---

## Phase 2 — Incomplete Feature Execution (Advanced Booking)

These features are fully scaffolded in the domain and API but have no runtime execution.

### 2.1 Recurring booking executor job

**Files:**
- Domain: `src/Booknova.Domain/AdvancedBooking/RecurringBookingTemplate.cs`
- Missing job: `src/Booknova.Worker/Jobs/RecurringBookingExecutorJob.cs`

**Problem:** `RecurringBookingTemplate` records are created but nothing reads them to generate actual `Booking` entities.  
**Fix:**
- Create `RecurringBookingExecutorJob` in the Worker project, registered in Hangfire on a daily cron (e.g., `0 1 * * *` — runs at 1 AM).
- Job logic:
  1. Fetch all active templates where the next occurrence date falls within the next N days (configurable, default 7).
  2. For each template, dispatch a `CreateBookingCommand` for the next occurrence.
  3. Mark the template's `NextOccurrenceDate` forward.
  4. Stop when `OccurrencesRemaining` hits 0; deactivate template.
- Handle failures gracefully (employee unavailable, slot taken → log, notify client, skip).

### 2.2 Waitlist notification job

**Files:**
- Domain: `src/Booknova.Domain/AdvancedBooking/WaitlistEntry.cs`
- Missing job: `src/Booknova.Worker/Jobs/WaitlistProcessorJob.cs`

**Problem:** When a booking is cancelled, clients on the waitlist for that slot are never notified. Waitlist entries never expire.  
**Fix:**
- Create `WaitlistProcessorJob` triggered on each `BookingCancelled` domain event (via `BookingCancelledHandler`).
- Job logic:
  1. Find the earliest `WaitlistEntry` matching the freed slot (same employee + date + service, ordered by `JoinedAt`).
  2. Send a notification (email + push) with a claim link valid for 30 minutes.
  3. If unclaimed after 30 minutes, move to the next entry in queue.
  4. On claim, dispatch `CreateBookingCommand` for that client.
- Add a separate cleanup job (daily) to expire `WaitlistEntry` records older than the booking date.
- Add `ExpiresAt` and `NotifiedAt` fields to `WaitlistEntry` to support this.

### 2.3 Temporary hold expiry cleanup job

**Files:**
- Domain: `src/Booknova.Domain/Bookings/TemporaryHold.cs`
- Missing job: `src/Booknova.Worker/Jobs/ExpiredHoldCleanupJob.cs`

**Problem:** Expired `TemporaryHold` records accumulate in the database and are only filtered at query time. No active cleanup runs.  
**Fix:**
- Create `ExpiredHoldCleanupJob` on a 5-minute Hangfire cron.
- Delete all `TemporaryHold` where `ExpiresAt < UtcNow`.
- Log count of cleaned records for observability.
- Make the hold duration (currently hardcoded 10 min) configurable via `appsettings.json`.

### 2.4 Queue position real-time updates

**File:** `src/Booknova.Domain/AdvancedBooking/QueueEntry.cs`, `src/Booknova.Api/Endpoints/AdvancedBookingEndpoints.cs`  
**Problem:** When a queue entry is marked served, other clients' queue positions are updated in-memory but no SignalR push is sent — clients must refresh manually.  
**Fix:**
- After each `ServeNext` operation, publish a `QueueUpdated` hub message via `IBookingNotificationService`.
- Client portal listens on `BookingHub` for `QueueUpdated` and refreshes position display automatically.

---

## Phase 3 — UI/UX Polish

### 3.1 NewBookingDialog — loading, error, and empty states

**File:** `src/Booknova.SharedUI/Components/NewBookingDialog.razor`  
**Problems:**
- No skeleton/spinner shown while fetching employees, services, or available slots.
- API errors are not surfaced — dialog silently stays open or fails.
- "No slots available" state has no fallback CTA (only waitlist option needs to appear here).

**Fix:**
- Add `_isLoading` flags for each async step; render `<MudSkeleton>` rows while loading.
- Catch API errors and show inline `<MudAlert Severity="Error">` with the message.
- When slots list is empty, show "No availability — join the waitlist?" with a single-click action.

### 3.2 BookingDetailsDialog — action feedback and optimistic UI

**File:** `src/Booknova.SharedUI/Components/BookingDetailsDialog.razor`  
**Problems:**
- Confirm/Complete/NoShow/Cancel actions have no loading indicator — clicking twice submits twice.
- After an action, the dialog closes but the list behind it doesn't refresh until the next SignalR push or manual reload.

**Fix:**
- Disable all action buttons while any action is in-flight (`_isSubmitting` flag).
- After a successful action, emit a `BookingStatusChanged` event from the dialog so the parent `Bookings.razor` can update the local list immediately (optimistic update).
- Add a `MudProgressLinear` bar at the top of the dialog while loading.

### 3.3 Calendar.razor — drag-and-drop rescheduling wiring

**File:** `src/Booknova.SharedUI/Pages/Calendar.razor`  
**Problem:** Drag-and-drop is implied in the UI but the `AppointmentMoved` event handler needs to call the reschedule API and handle the response. Unclear if the SignalR push after reschedule is wired up.  
**Fix:**
- In the `OnAppointmentMoved` callback, call `PATCH /api/bookings/{id}/reschedule` with the new date/time.
- On success, show a toast (`MudSnackbar`) with the new time.
- On failure (slot taken, validation error), revert the drag visually and show the error.
- After fix 1.2, the `BookingRescheduled` hub message will automatically update other connected clients.

### 3.4 Bookings.razor — filter persistence and pagination

**File:** `src/Booknova.SharedUI/Pages/Bookings.razor`  
**Problems:**
- Status filter and search text reset on every navigation — no state preservation.
- No pagination — all bookings for the day load at once (could be 100+ for busy salons).

**Fix:**
- Preserve filter state in `NavigationManager` query parameters so the URL reflects the filter (`?status=Confirmed&q=Anna`).
- Add server-side pagination to `GetBookingsQuery` (add `Page` + `PageSize` parameters, default 25).
- Add `GetBookingsQueryHandler` total count return so the UI can show a `MudPagination` component.

### 3.5 ClientBook.razor — step validation and back navigation

**File:** `src/Booknova.SharedUI/Pages/ClientPortal/ClientBook.razor`  
**Problems:**
- No explicit validation message if the client tries to advance a step without completing required fields.
- "Back" navigation loses previously selected services (state reset).

**Fix:**
- Add inline validation alerts per step (not just disabled "Next" button).
- Lift step state into a `BookingWizardState` class (or `[CascadingParameter]`) so going Back restores all previous selections.
- Show a summary sidebar (sticky on desktop, drawer on mobile) with the running total price as services are added.

### 3.6 Real-time calendar sync after external booking

**Files:** `src/Booknova.SharedUI/Pages/Calendar.razor`, `src/Booknova.SharedUI/Pages/Bookings.razor`  
**Problem:** When a booking is created/cancelled by another user (or via client portal), the staff calendar only updates if a SignalR message arrives. If the hub connection drops and reconnects, missed events are lost.  
**Fix:**
- On SignalR reconnect, fetch fresh bookings for the current day via the API (delta refresh).
- Add `HubConnection.Reconnected` handler that triggers a data reload.
- Show a subtle "Reconnecting…" banner when hub is disconnected.

---

## Phase 4 — New Features & Enhancements

### 4.1 InProgress booking status

**Problem:** There is no way to mark a booking as "started" — staff check in a client and the booking jumps from Confirmed straight to Completed.  
**Fix:**
- Add `InProgress` to `BookingStatus` enum.
- Add valid transition: `Confirmed → InProgress → Completed`.
- Add `StartBooking` command + handler (minimal — just updates status, sets `StartedAt`).
- Expose `POST /api/bookings/{id}/start` endpoint.
- In `BookingDetailsDialog`, show "Start" button when status is `Confirmed`.

### 4.2 Configurable temporary hold duration

**File:** `src/Booknova.Domain/Bookings/TemporaryHold.cs`, `src/Booknova.Application/Bookings/Commands/CreateBooking/CreateBookingCommandHandler.cs`  
**Problem:** 10-minute hold is hardcoded.  
**Fix:**
- Add `BookingSettings:TemporaryHoldMinutes` (default 10) to `appsettings.json`.
- Inject `IOptions<BookingSettings>` into `CreateBookingCommandHandler`.
- Use configured value when creating `TemporaryHold`.

### 4.3 Advance payment enforcement

**Problem:** System calculates and displays advance payment requirements but does not block booking creation if payment hasn't been received.  
**Fix:**
- Add `PaymentStatus` enum (`NotRequired`, `Pending`, `Received`) to `Booking`.
- Add `AdvancePaymentReceivedAt` property.
- In `UpdateBookingStatusCommandHandler`, block `Confirmed` transition if advance payment is required and `PaymentStatus != Received` (configurable — some salons may want soft enforcement).
- Add `POST /api/bookings/{id}/mark-paid` endpoint for front-desk to record manual payment.
- Show payment status badge in `BookingDetailsDialog`.

### 4.4 Salon timezone field

**Problem:** Needed by fix 1.1 — salons in different timezones need a stored `TimeZoneId` to convert UTC slot times for display.  
**Fix:**
- Add `TimeZoneId` (IANA string, e.g., `"Europe/Bucharest"`) to `Salon` entity and EF configuration.
- Add migration.
- Expose in `SalonEndpoints` (PATCH update).
- Use `TimeZoneInfo.FindSystemTimeZoneById(salon.TimeZoneId)` in slot calculations and UI display.

### 4.5 Booking duration guard

**Problem:** No validation prevents booking a single client for 14 hours in one day (e.g., 10 services stacked).  
**Fix:**
- Add `MaxBookingDurationMinutes` to `BookingSettings` (default 480 — 8 hours).
- In `CreateBookingCommandValidator`, sum total service durations and return a validation error if exceeded.

---

## Implementation Order

| Priority | Item | Effort | Impact |
|---|---|---|---|
| P0 | 1.1 Timezone bug | Small | High — correctness |
| P0 | 1.2 BookingRescheduled handler | Small | High — silent failure |
| P1 | 2.1 Recurring booking job | Medium | High — feature dead without it |
| P1 | 2.2 Waitlist notification job | Medium | High — feature dead without it |
| P1 | 3.1 NewBookingDialog loading/errors | Small | High — daily UX |
| P1 | 3.2 BookingDetailsDialog feedback | Small | High — daily UX |
| P2 | 1.3 Reschedule repricing | Medium | Medium — edge case |
| P2 | 1.4 Package reservation in slots | Medium | Medium — correctness |
| P2 | 2.3 Expired hold cleanup | Small | Medium — hygiene |
| P2 | 3.3 Calendar drag-drop wiring | Medium | Medium — feature |
| P2 | 3.6 Real-time reconnect refresh | Small | Medium — reliability |
| P3 | 3.4 Filter persistence + pagination | Medium | Medium — scalability |
| P3 | 3.5 Wizard state + back nav | Medium | Medium — UX |
| P3 | 4.1 InProgress status | Small | Low-Medium |
| P3 | 4.4 Salon timezone field | Small | Blocker for 1.1 |
| P4 | 4.2 Configurable hold duration | Tiny | Low |
| P4 | 4.3 Advance payment enforcement | Large | Low-Medium |
| P4 | 4.5 Duration guard | Tiny | Low |
| P4 | 2.4 Queue real-time updates | Small | Low |

---

## Notes

- Phase 1 items can be done in any order independently.
- Fix 4.4 (salon timezone) must be done before or alongside fix 1.1.
- Fix 1.2 (rescheduled event handler) unblocks fix 3.3 (calendar drag-drop SignalR).
- Advanced booking jobs (2.1, 2.2) should be done together since both need Hangfire registration in `Worker`.
- All new Hangfire jobs need idempotency — protect against double-execution with a distributed lock or Hangfire's built-in `DisableConcurrentExecution`.
