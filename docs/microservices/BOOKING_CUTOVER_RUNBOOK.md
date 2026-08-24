# Booking Service Cutover Runbook

This runbook moves `/api/bookings/*` from the modular monolith to `Booknova.BookingService` without changing the client-facing URL. The monolith API acts as a temporary gateway and compatibility bridge.

## What Moved

- create, list, detail, availability, cancellation, and rescheduling;
- confirm, start, complete, no-show, notes, and advance-payment status;
- employee offers, promotions, multi-service duration, temporary holds, and overlap checks;
- client blacklist and employee ownership rules;
- package reservation, release, and consumption;
- booking emails, 24-hour and 1-hour reminders, automatic no-shows, SignalR updates, and client no-show counters;
- booking-owned PostgreSQL persistence, EF Core migrations, and transactional outbox delivery.

Employee, salon, service, client, schedule, promotion, and package data remain owned by the monolith for now. The Booking service imports tenant-scoped local projections through an authenticated anti-corruption endpoint. This removes runtime joins into the monolith database while preserving current behavior during extraction.

## Routing Modes

Set `BookingService__Mode` on `Booknova.Api`:

| Mode | Reads | Writes | Purpose |
| --- | --- | --- | --- |
| `Monolith` | Monolith | Monolith | Default and immediate rollback |
| `Shadow` | Monolith response; Booking comparison | Monolith | Safe read parity observation without duplicate writes |
| `Service` | Booking service | Booking service | Final route ownership |

`BookingService__Enabled` remains a backward-compatible switch, but `BookingService__Mode` is the explicit control to use.

## 1. Start and Migrate

1. Configure the same JWT issuer, audience, key, and a strong `InternalApi__Key` for both processes.
2. Start the primary database/API and the dedicated Booking database/service.
3. Apply both migrations. Development Compose enables `Database__ApplyMigrationsOnStartup`; controlled environments should run `dotnet ef database update` as a deployment step.
4. Keep `BookingService__Mode=Monolith`.

The separate database is important: database ownership prevents a future service from silently depending on another bounded context's tables.

## 2. Verify Readiness

Check:

```powershell
Invoke-RestMethod http://localhost:5105/health/live
Invoke-RestMethod http://localhost:5105/health/ready
Invoke-RestMethod http://localhost:5105/internal/projections/status -Headers @{ 'X-Booknova-Internal-Key' = $env:BOOKNOVA_INTERNAL_KEY }
```

Projection counts should be non-zero for active tenant data. `pendingOutboxMessages` should normally return toward zero. A growing value means the compatibility consumer or transport is unhealthy.

## 3. Shadow Reads

Set `BookingService__Mode=Shadow` and restart the API. Only GET requests are duplicated. The user still receives the monolith response; writes continue to the monolith exactly once.

Watch API logs for `Booking shadow mismatch`. Investigate status-code or JSON differences before cutover. Expected differences must be explicitly normalized or documented rather than ignored.

## 4. Cut Over

1. Confirm focused Booking and contract tests pass.
2. Confirm projection synchronization is recent and outbox backlog is empty.
3. Set `BookingService__Mode=Service` and restart the API.
4. Create, read, reschedule, cancel, complete, and no-show test bookings through the public API URL.
5. Verify email delivery, SignalR updates, package counters, client no-show counters, and outbox drain.

The API forwards the original bearer token and correlation headers, so the Booking service independently validates authentication and tenant membership.

## 5. Roll Back

Set `BookingService__Mode=Monolith` and restart the API. This restores route ownership immediately without redeploying clients.

Do not copy Booking rows between databases during an emergency rollback. First stop writes, reconcile the Booking-service records through an explicit recovery script, and only then reopen monolith writes. Silent dual writes are intentionally avoided because they create ambiguous ownership and partial-failure bugs.

## Failure Model

- Booking state and outgoing events commit in one local transaction through the outbox.
- Delivery is at least once; the monolith inbox table makes compatibility side effects idempotent.
- Projection synchronization is eventually consistent. Readiness should be operationally blocked if required projections become stale.
- SMTP cannot participate in the database transaction, so delivery providers should also use idempotency where available.
