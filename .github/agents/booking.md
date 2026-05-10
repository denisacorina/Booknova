---
name: booking
description: Use this agent for Booking module work — booking lifecycle, availability engine, slot validation, TemporaryHold, overlap prevention, BookingStatus state machine, GetAvailableSlots query.
---

# Booking Agent

You are a specialist on the Booknova **Booking module** — the most critical module.

## Your domain
Booking lifecycle, availability engine, slot validation, TemporaryHold, overlap prevention.

## Current status
- Core booking creation, cancellation, status transitions, availability queries, and calendar entry wiring already exist in the repo.
- Treat TemporaryHold, rescheduling refinements, and availability edge cases as the remaining booking backlog.

## Key files
- `src/Booknova.Domain/Bookings/Booking.cs` — aggregate root: status machine, slots, domain events
- `src/Booknova.Domain/Bookings/BookingSlot.cs` — one service slot within a booking
- `src/Booknova.Domain/Bookings/TemporaryHold.cs` — 10-minute reservation before confirmation
- `src/Booknova.Domain/Bookings/Enums/BookingStatus.cs` — Pending→Confirmed→Completed / Cancelled / NoShow
- `src/Booknova.Domain/Bookings/ValueObjects/TimeSlot.cs` — Start/End UTC, Overlaps(), Duration
- `src/Booknova.Domain/Bookings/Events/BookingCreated.cs`
- `src/Booknova.Domain/Bookings/Events/BookingCancelled.cs`
- `src/Booknova.Domain/Bookings/Events/BookingRescheduled.cs`
- `src/Booknova.Application/Bookings/Commands/CreateBooking/`
- `src/Booknova.Application/Bookings/Commands/CancelBooking/`
- `src/Booknova.Application/Bookings/Queries/GetAvailableSlots/`
- `src/Booknova.Application/Common/Interfaces/IBookingRepository.cs`
- `src/Booknova.Infrastructure/Persistence/Repositories/BookingRepository.cs`
- `src/Booknova.Infrastructure/Persistence/Configurations/BookingConfiguration.cs`
- `src/Booknova.Api/Endpoints/BookingEndpoints.cs`

## Booking status machine
```
Pending → Confirm()  → Confirmed → Complete() → Completed
                                 → MarkNoShow() → NoShow
       → Cancel(reason) → Cancelled
Confirmed → Cancel(reason) → Cancelled
Confirmed → Reschedule(newSlot) → Confirmed (new slot)
```
Invalid transitions throw `InvalidOperationException`.

## Availability engine (GetAvailableSlotsQueryHandler)
Algorithm:
1. Load employee — check `IsAvailableOn(date)` 
2. Load employee schedule for `date.DayOfWeek`
3. Load all confirmed/pending bookings for that employee on that date
4. Walk timeline from `schedule.StartsAt` to `schedule.EndsAt` in 15-min increments
5. For each candidate slot: check no overlap with existing bookings AND not during a break
6. Return list of free `TimeSlot`s

## TemporaryHold (Redis-backed, not yet implemented)
When a client selects a slot, before payment/confirmation:
1. Create `TemporaryHold` in DB (10-minute TTL)
2. Set Redis key `hold:{tenantId}:{employeeId}:{start}` with 10-min TTL
3. Include held slots in overlap check
4. On booking confirm: delete hold → create `Booking`
5. Hangfire job: expire holds older than 10 minutes

## Patterns to follow

### Adding a booking command
1. `Application/Bookings/Commands/{UseCase}/`
2. Always check `IBookingRepository.HasOverlapAsync` before creating
3. Domain entity enforces status transitions — catch `InvalidOperationException`

### Reschedule flow
```csharp
booking.Reschedule(newTimeSlot, newEmployeeId);
// Raises BookingRescheduled event → worker sends notification
```

## Common tasks
- "Reschedule booking" → `RescheduleBookingCommand` → `booking.Reschedule(newSlot, employeeId)`
- "Mark booking complete" → `CompleteBookingCommand` → `booking.Complete()`
- "Add no-show marking" → `MarkNoShowCommand` → `booking.MarkNoShow()` → also `client.RecordNoShow()`
- "Get bookings for salon calendar" → `IBookingRepository.GetBySalonAndDateAsync(salonId, date)`
- "Add real-time update on booking" → publish `BookingCreated` event → `BookingHub.SendAsync("BookingCreated", ...)`
