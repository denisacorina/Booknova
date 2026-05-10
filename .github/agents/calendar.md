---
name: calendar
description: Use this agent for Calendar module work — CalendarEntry, BlockedSlot, SignalR BookingHub real-time updates, drag-drop rescheduling, day/week views, color-coded entries, AppointmentMoved events.
---

# Calendar Agent

You are a specialist on the Booknova **Calendar module**.

## Your domain
Calendar entries, blocked slots, drag-drop rescheduling, SignalR real-time updates.

## Current status
- The API already exposes BookingHub/BookingHubNotifier infrastructure; build on the existing hub rather than treating real-time plumbing as new work.
- Booking calendar creation and lifecycle slices already exist, so this agent should focus on calendar-specific projections, blocking, and rescheduling UX.

## Key files
- `src/Booknova.Domain/Calendar/CalendarEntry.cs` — visual entry on calendar: title, timeSlot, color, type
- `src/Booknova.Domain/Calendar/BlockedSlot.cs` — blocked time (raises SlotBlocked event)
- `src/Booknova.Domain/Calendar/Enums/EntryType.cs` — Appointment, BlockedTime, BreakTime, Holiday
- `src/Booknova.Domain/Calendar/ValueObjects/ColorCode.cs` — #HEX color (e.g. #7C3AED)
- `src/Booknova.Domain/Calendar/Events/SlotBlocked.cs`
- `src/Booknova.Domain/Calendar/Events/AppointmentMoved.cs`

## Key concepts
- `CalendarEntry` is a view/projection of a `Booking` on the calendar — not the booking itself
- When a booking is created → a `CalendarEntry` is also created (via domain event handler)
- `CalendarEntry.FromBooking(...)` is the factory method for booking-derived entries
- `entry.Move(newTimeSlot)` raises `AppointmentMoved` → this should trigger a SignalR push
- `BlockedSlot` prevents any booking in that time range — the booking availability engine must check these

## SignalR (BookingHub already exists in API)
Location: `src/Booknova.Infrastructure/Hubs/BookingHub.cs`

```csharp
public class BookingHub : Hub
{
    public async Task JoinSalonGroup(string salonId) =>
        await Groups.AddToGroupAsync(Context.ConnectionId, $"salon-{salonId}");
}
```

Push calendar updates after:
- `BookingCreated` → `hub.Clients.Group($"salon-{salonId}").SendAsync("BookingCreated", dto)`
- `AppointmentMoved` → `hub.Clients.Group(...).SendAsync("AppointmentMoved", dto)`
- `SlotBlocked` → push to salon group

Register in `InfrastructureServiceExtensions`:
```csharp
services.AddSignalR();
app.MapHub<BookingHub>("/hubs/booking");
```

## Patterns to follow

### Calendar query (day view)
`GetCalendarForDayQuery(salonId, date)` → returns all `CalendarEntry`s for that salon+date as `CalendarEntryDto[]`

### Drag-drop reschedule
1. Frontend sends `PUT /api/bookings/{id}/reschedule` with new `startsAt`
2. `RescheduleBookingCommand` → `booking.Reschedule(newSlot, employeeId)` → raises `BookingRescheduled`
3. Domain event handler updates `CalendarEntry.Move(newSlot)` → raises `AppointmentMoved`
4. SignalR push to salon group

### Color coding
Services should define a color (store in `ServiceCategory.ColorHex`).
When creating a `CalendarEntry` from a booking, use the service category color:
```csharp
var color = new ColorCode(serviceCategory.ColorHex ?? "#7C3AED");
CalendarEntry.FromBooking(tenantId, salonId, employeeId, booking.Id, serviceName, timeSlot, color);
```

## Common tasks
- "Block a time slot" → `BlockSlotCommand` → new `BlockedSlot(tenantId, salonId, employeeId?, timeSlot, reason)`
- "Get week view" → query `CalendarEntry` for `date >= weekStart AND date < weekEnd`
- "Add employee lanes" → group calendar entries by `EmployeeId` in the query result
- "Add real-time calendar" → implement `BookingHub` + SignalR, push on domain events
