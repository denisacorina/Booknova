# Current Implementation Snapshot — Booknova

> Single-file snapshot of the currently implemented platform (tenant-aware SaaS).
> Covers implemented modules, API/UI wiring, and three embedded diagrams: database, architecture, and booking flow.

## Implementation Summary

- Platform: Modular monolith using Clean Architecture + DDD.
- Backend: ASP.NET Core 9 Minimal APIs with MediatR CQRS handlers.
- Persistence: PostgreSQL (EF Core) + Redis for temporary holds/cache + Hangfire jobs in worker service.
- Realtime: SignalR BookingHub for tenant-scoped realtime notifications.
- UI: Shared Blazor UI (`src/Booknova.SharedUI`) used by Web; MAUI mobile is pending and excluded from this snapshot.
- Auth/Tenancy: JWT authentication; tenant resolved from `X-Tenant-Id` header and enforced via global EF query filters.

Source-of-truth used: [ARCHITECTURE.md], [COMPLETED_WORK_CHECKLIST.md], `src/Booknova.Api/Program.cs`, and the SharedUI pages under `src/Booknova.SharedUI/Pages`.

## Module Coverage Matrix (current implementation)

| Module | Domain | Application | Infrastructure | API Endpoints | Web UI (SharedUI) |
|---|:--:|:--:|:--:|:--:|:--:|
| Identity | ✓ | ✓ | ✓ | ✓ (/api/auth) | ✓ (login/register pages)
| Tenants | ✓ | ✓ | ✓ | ✓ (/api/tenants, admin endpoints) | ✓ (admin/tenant pages)
| Salons | ✓ | ✓ | ✓ | ✓ (/api/salons) | ✓ (Salon settings, preview, listing)
| Employees | ✓ | ✓ | ✓ | ✓ (/api/employees) | ✓ (Employees page)
| Services | ✓ | ✓ | ✓ | ✓ (/api/services) | ✓ (Services page)
| Clients | ✓ | ✓ | ✓ | ✓ (/api/clients) | ✓ (Clients page + client portal)
| Bookings | ✓ | ✓ | ✓ | ✓ (/api/bookings, available-slots) | ✓ (Bookings, Calendar, NewBookingDialog)
| Calendar | ✓ | ✓ | ✓ | ✓ (calendar-related endpoints) | ✓ (Calendar page, client booking flow)
| Loyalty | ✓ | ✓ | ✓ | ✓ (/api/loyalty) | ✓ (Loyalty page)
| Marketplace | ✓ | ✓ | ✓ | ✓ (/api/marketplace) | ✓ (Marketplace page)
| Reviews | ✓ | ✓ | ✓ | ✓ (/api/reviews) | ✓ (Reviews page)
| WhiteLabel | ✓ | ✓ | ✓ | ✓ (/api/whitelabel) | ✓ (White-label settings)
| AdvancedBooking | ✓ | ✓ | ✓ | ✓ (/api/advanced-booking) | ✓ (Advanced booking flows)
| Reports / Jobs | ✓ | ✓ | ✓ | ✓ (/api/reports) | ✓ (Reports page)
| Admin | ✓ | ✓ | ✓ | ✓ (admin endpoints) | ✓ (admin pages)

Notes:
- The matrix reflects the repository status as of this snapshot; the MAUI mobile phase remains pending and is intentionally excluded.
- API endpoint presence is inferred from `src/Booknova.Api/Program.cs` mapping and `Endpoints/` folder naming conventions.

## Key Use-Cases Wired End-to-End (examples)

- Client booking: UI (ClientBook) → GET available slots → POST booking → Booking created, stored, temporary hold placed in Redis, domain event published → SignalR notifies tenant group → Worker jobs handle reminders/no-show marks.
- Salon management: UI (Settings/Salon) → PATCH /api/salons/{id} → Application handler validates and updates domain aggregate → persisted via EF Core.
- Employee schedule edit: UI (Employee schedule editor) → POST/PATCH endpoints → Application validates schedule rules → saved in DB.
- Client management: UI (Clients) → GET/POST /api/clients → Application handles creation and deduplication → saved in DB.

## Diagrams

**Database (ER) — simplified view**

```mermaid
erDiagram
    TENANT ||--o{ SALON : owns
    SALON ||--o{ SALON_LOCATION : has
    SALON ||--o{ EMPLOYEE : employs
    SALON ||--o{ SERVICE : offers
    SALON ||--o{ BOOKING : "receives"
    CLIENT ||--o{ BOOKING : "makes"
    BOOKING ||--o{ BOOKING_SLOT : "contains"
    EMPLOYEE ||--o{ BOOKING_SLOT : "assigned_to"
    BOOKING }o--|| TIME_SLOT : "uses"
    APP_USER ||--o{ EMPLOYEE : "user_profile"
    APP_USER ||--o{ REFRESH_TOKEN : "issues"
    SALON ||--o{ BLOCKED_SLOT : "blocks"
    BOOKING ||--o{ PAYMENT : "may_have"

    %% Entity attributes (simplified)
    TENANT {
      uuid id PK
      string name
      string slug
    }
    SALON {
      uuid id PK
      uuid tenantId FK
      string name
    }
    CLIENT {
      uuid id PK
      uuid tenantId FK
      string email
      string phone
    }
    BOOKING {
      uuid id PK
      uuid salonId FK
      uuid clientId FK
      string status
      timestamptz start
      timestamptz end
    }
    BOOKING_SLOT {
      uuid id PK
      uuid bookingId FK
      uuid employeeId FK
      uuid serviceId FK
    }
    EMPLOYEE {
      uuid id PK
      uuid salonId FK
      string firstName
      string lastName
    }
    SERVICE {
      uuid id PK
      uuid salonId FK
      int durationMinutes
      decimal price
    }
    REFRESH_TOKEN {
      uuid id PK
      uuid userId FK
      timestamptz expiresAt
    }
```

**Architecture — high-level request & subsystem diagram**

```mermaid
flowchart LR
  subgraph ClientLayer
    Browser["Web / SharedUI (Blazor)"]
    Mobile["Mobile (MAUI) — pending"]
  end

  Browser -->|HTTP / WebSockets| API["Booknova.Api (Minimal APIs)"]
  API -->|MediatR| Application["Application Layer (Handlers, Validators)"]
  Application --> Repos["Repositories (EF Core)"]
  Repos -->|SQL| Postgres[(PostgreSQL)]

  Application -->|Redis cache / temporary holds| Redis[(Redis)]
  API -->|SignalR| BookingHub["BookingHub (SignalR)"]
  BookingHub --> Browser

  Worker["Booknova.Worker (Hangfire)"] -->|Reads DB / Redis| Repos
  Worker -->|Dispatch emails/jobs| EmailSvc["Email / Notification Service"]

  API -->|Auth| Identity["Identity (JWT, Refresh tokens)"]

  style Postgres fill:#f9f,stroke:#333,stroke-width:1px
  style Redis fill:#fa9,stroke:#333,stroke-width:1px
  style Worker fill:#efe,stroke:#333,stroke-width:1px
```

**Flow — Booking creation (sequence)**

```mermaid
sequenceDiagram
    participant UI as Client UI
    participant API as Booknova.Api
    participant App as Application (Handler)
    participant Repo as Repositories / EF Core
    participant Redis as Redis (TemporaryHold)
    participant Hub as BookingHub (SignalR)
    participant Worker as Hangfire Worker

    UI->>API: GET /api/bookings/available-slots?salonId=...&serviceId=...
    API->>App: Query GetAvailableSlotsQuery
    App->>Repo: load schedules, bookings (check overlaps)
    Repo-->>App: available slots
    App-->>API: return slots
    UI->>API: POST /api/bookings {slot, client, services}
    API->>App: CreateBookingCommand
    App->>Repo: Add Booking + BookingSlots; SaveChanges
    App->>Redis: Create TemporaryHold(key, 10m TTL)
    App-->>API: 201 Created (bookingId)
    App->>Hub: Publish BookingCreatedEvent -> Clients.Group("tenant:{id}")
    Hub-->>UI: Notify tenant clients (refresh calendar)
    Note over App,Repo: Domain events dispatched and handled (notifications)
    Worker->>Repo: (later) process reminders / check no-shows
    Worker->>EmailSvc: send reminder/cancellation emails
```

## Gaps & Next Steps

- MAUI mobile app is pending (excluded from this snapshot).
- The module coverage matrix is derived from the repo wiring present in `src/Booknova.Api/Program.cs` and SharedUI pages; I will perform a cross-check of all endpoint files and page routes to validate per-endpoint coverage if you want me to (recommended for a full authoritative matrix).
- If you prefer separate diagram files (SVG/PNG) rather than embedded Mermaid, I can export them next.

---

_Last updated: 2026-05-13 — generated from repository sources for a single-file, point-in-time implementation snapshot._
