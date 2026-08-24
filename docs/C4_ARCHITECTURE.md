# Booknova C4 Architecture

This document describes the current architecture implemented in the repository. The diagrams use Mermaid's C4 syntax and are intended to render directly in GitHub and compatible Markdown viewers.

## Scope

- The modular monolith remains the default route owner and rollback target while the API supports controlled Booking shadow traffic and cutover.
- The Booking service implements the complete booking route contract, lifecycle automation, local projections, transactional outbox, and a dedicated PostgreSQL database.
- The Web and Mobile clients share the `Booknova.SharedUI` Razor components and API client services.
- The API follows Clean Architecture boundaries: presentation, application, domain, and infrastructure.
- `Booknova.SharedContracts` contains dependency-free, versioned integration-event contracts shared across process boundaries.

## Level 1: System Context

```mermaid
C4Context
    title System Context - Booknova

    Person(client, "Salon Client", "Discovers salons, books appointments, and manages bookings")
    Person(staff, "Salon Staff", "Owners, managers, and employees who operate a salon")
    Person(admin, "Platform Administrator", "Moderates tenants and configures platform settings")

    System(booknova, "Booknova", "Multi-tenant salon booking, operations, marketplace, and billing platform")

    System_Ext(identityProviders, "External Identity Providers", "Google OAuth and Apple OpenID Connect")
    System_Ext(stripe, "Stripe", "Subscriptions, checkout, billing portal, and payment webhooks")
    System_Ext(mail, "SMTP Mail Service", "Delivers booking, account, onboarding, and report emails")

    Rel(client, booknova, "Books and manages appointments", "HTTPS")
    Rel(staff, booknova, "Manages salon operations", "HTTPS")
    Rel(admin, booknova, "Administers the platform", "HTTPS")
    Rel(booknova, identityProviders, "Authenticates users", "OAuth 2.0 / OIDC")
    Rel(booknova, stripe, "Manages tenant billing", "HTTPS / webhooks")
    Rel(booknova, mail, "Sends transactional notifications", "SMTP")
```

## Level 2: Containers

```mermaid
C4Container
    title Container Diagram - Booknova

    Person(client, "Salon Client")
    Person(staff, "Salon Staff")
    Person(admin, "Platform Administrator")

    System_Boundary(booknova, "Booknova") {
        Container(web, "Web Application", ".NET 10, Blazor Web App, MudBlazor", "Serves staff and client portals using server and WebAssembly interactivity")
        Container(mobile, "Mobile Application", ".NET MAUI Blazor Hybrid", "Provides mobile booking, QR check-in, biometric access, and settings")
        Container(api, "Application API and Migration Gateway", "ASP.NET Core Minimal APIs, MediatR, SignalR", "Owns remaining APIs and switches Booking traffic between monolith, shadow comparison, and extracted service")
        Container(bookingService, "Booking Service", "ASP.NET Core Minimal API, EF Core", "Owns booking lifecycle, availability, automation, projections, and transactional integration events")
        Container(worker, "Background Worker", ".NET Worker Service, Hangfire", "Runs reminders, hold cleanup, no-show marking, reports, waitlist, retention, and recurring-booking jobs")
        ContainerDb(postgres, "Primary Database", "PostgreSQL 16", "Stores tenant business data, identity data, audit records, and Hangfire jobs")
        ContainerDb(bookingPostgres, "Booking Database", "PostgreSQL 16", "Stores booking aggregates, slots, holds, local projections, automation markers, and outbox messages")
        ContainerDb(redis, "Cache and Key Store", "Redis 7", "Stores distributed cache entries and ASP.NET Data Protection keys")
        Container(seq, "Log Server", "Seq", "Collects structured API logs")
    }

    System_Ext(identityProviders, "External Identity Providers", "Google and Apple")
    System_Ext(stripe, "Stripe", "Subscription billing")
    System_Ext(mail, "SMTP Mail Service", "Transactional email delivery")

    Rel(client, web, "Uses", "HTTPS")
    Rel(client, mobile, "Uses", "Native app")
    Rel(staff, web, "Uses", "HTTPS")
    Rel(staff, mobile, "Uses", "Native app")
    Rel(admin, web, "Uses", "HTTPS")

    Rel(web, api, "Calls APIs and receives booking updates", "HTTPS/JSON, WebSocket/SignalR")
    Rel(mobile, api, "Calls APIs and receives booking updates", "HTTPS/JSON, WebSocket/SignalR")
    Rel(api, postgres, "Reads and writes business, identity, audit, and job data", "EF Core / Npgsql")
    Rel(api, redis, "Uses cache and persisted Data Protection keys", "RESP")
    Rel(api, seq, "Writes structured logs", "HTTP")
    Rel(api, identityProviders, "Performs external sign-in", "OAuth 2.0 / OIDC")
    Rel(api, stripe, "Creates customers and billing sessions", "HTTPS")
    Rel(stripe, api, "Sends signed billing events", "HTTPS webhook")
    Rel(api, mail, "Sends immediate notifications", "SMTP")
    Rel(api, bookingService, "Proxies or shadows /api/bookings", "HTTPS/JSON")
    Rel(bookingService, api, "Imports projections and delivers compatibility events", "Authenticated HTTP")
    Rel(bookingService, bookingPostgres, "Reads and writes owned booking data", "EF Core / Npgsql")

    Rel(worker, postgres, "Reads domain data and processes Hangfire jobs", "EF Core / Npgsql")
    Rel(worker, redis, "Uses shared infrastructure services", "RESP")
    Rel(worker, mail, "Sends reminders and scheduled reports", "SMTP")
```

## Level 3: API Components

```mermaid
C4Component
    title Component Diagram - Booknova Application API

    Container(web, "Web Application", "Blazor", "Browser-facing UI")
    Container(mobile, "Mobile Application", ".NET MAUI", "Native mobile UI")
    Container(worker, "Background Worker", ".NET Worker Service", "Executes scheduled application workflows")
    ContainerDb(postgres, "Primary Database", "PostgreSQL", "Application, identity, audit, and job data")
    ContainerDb(redis, "Cache and Key Store", "Redis", "Cache and Data Protection keys")
    System_Ext(externalServices, "External Services", "Identity providers, Stripe, SMTP, and Seq")

    Container_Boundary(api, "Application API") {
        Component(presentation, "API Presentation", "Minimal API endpoints, middleware, JWT, SignalR, Swagger", "Handles HTTP requests, authorization, tenant resolution, errors, rate limits, and real-time connections")
        Component(application, "Application Layer", "MediatR, CQRS, FluentValidation, Mapster", "Coordinates use cases through commands, queries, validation, and application interfaces")
        Component(domain, "Domain Model", ".NET class library", "Contains aggregates, entities, value objects, domain rules, and domain events")
        Component(infrastructure, "Infrastructure Adapters", "EF Core, Identity, Redis, Stripe.net, SMTP, Serilog", "Implements persistence, identity, caching, billing, notifications, audit, and logging")
        Component(scheduling, "Job Scheduling and Dashboard", "Hangfire", "Persists background jobs and exposes their operational dashboard")
    }

    Rel(web, presentation, "Calls", "HTTPS/JSON and SignalR")
    Rel(mobile, presentation, "Calls", "HTTPS/JSON and SignalR")
    Rel(presentation, application, "Dispatches commands and queries", "In-process")
    Rel(presentation, scheduling, "Schedules jobs and displays job state", "In-process")
    Rel(application, domain, "Uses domain behavior", "In-process")
    Rel(application, infrastructure, "Calls interfaces implemented by", "Dependency injection")
    Rel(infrastructure, domain, "Persists and reconstructs", "In-process")
    Rel(infrastructure, postgres, "Reads and writes", "EF Core / Npgsql")
    Rel(infrastructure, redis, "Caches and stores keys", "RESP")
    Rel(infrastructure, externalServices, "Integrates with", "HTTPS, SMTP, HTTP")
    Rel(scheduling, postgres, "Stores jobs", "Npgsql")
    Rel(worker, application, "Executes application workflows", "In-process")
    Rel(worker, infrastructure, "Uses adapters", "Dependency injection")
```

## Level 3: Booking Components

```mermaid
C4Component
    title Component Diagram - Extracted Booking Service

    Container(api, "Application API and Migration Gateway", "ASP.NET Core", "Routes traffic and hosts temporary compatibility endpoints")
    ContainerDb(primaryDb, "Primary Database", "PostgreSQL", "Current owners of client, salon, employee, service, and package data")
    ContainerDb(bookingDb, "Booking Database", "PostgreSQL", "Booking-owned state, projections, markers, and outbox")
    System_Ext(mail, "SMTP Mail Service", "Transactional email delivery")

    Container_Boundary(bookingService, "Booking Service") {
        Component(httpApi, "Booking HTTP API", "Minimal APIs, JWT", "Preserves the public Booking v1 contract and tenant authorization")
        Component(commands, "Command Service", "Application service", "Creates and transitions bookings using isolated domain rules")
        Component(queries, "Query and Availability Service", "EF Core queries", "Lists bookings and calculates slots from local projections")
        Component(domain, "Booking Domain", ".NET domain model", "Owns booking, slot, hold, payment, package, and lifecycle invariants")
        Component(projections, "Projection Synchronizer", "Background service", "Imports temporary tenant-scoped dependency snapshots")
        Component(automation, "Booking Automation", "Background service", "Cleans holds, schedules reminders, and marks no-shows")
        Component(outbox, "Outbox Dispatcher", "Background service", "Retries and delivers versioned integration events")
        Component(persistence, "Booking Persistence", "EF Core", "Maps the service-owned schema and migrations")
    }

    Rel(api, httpApi, "Proxies or shadows public requests", "HTTP/JSON")
    Rel(httpApi, commands, "Executes writes")
    Rel(httpApi, queries, "Executes reads")
    Rel(commands, domain, "Applies lifecycle rules")
    Rel(commands, persistence, "Commits state and outbox atomically")
    Rel(queries, persistence, "Reads owned state and projections")
    Rel(projections, api, "Fetches anti-corruption snapshots", "Authenticated HTTP")
    Rel(projections, persistence, "Replaces local projections")
    Rel(automation, persistence, "Reads due work and commits markers/events")
    Rel(outbox, persistence, "Reads pending messages")
    Rel(outbox, api, "Delivers compatibility events", "Authenticated HTTP")
    Rel(api, primaryDb, "Applies idempotent client/package side effects")
    Rel(api, mail, "Sends booking emails after consuming events", "SMTP")
    Rel(persistence, bookingDb, "Reads and writes", "Npgsql")
```

The projection synchronizer is transitional. As Salon, Employee, Service Catalog, and Client become services, their versioned events replace full snapshot imports.

## Deployment View

```mermaid
C4Deployment
    title Deployment Diagram - Current Docker Compose Topology

    Deployment_Node(userDevice, "User Device", "Browser or mobile device") {
        Container(browser, "Browser Client", "HTML, CSS, JavaScript, Blazor", "Runs the web user interface")
        Container(mobileApp, "Installed Mobile App", ".NET MAUI Blazor Hybrid", "Runs the native mobile user interface")
    }

    Deployment_Node(dockerHost, "Docker Host", "Docker Compose") {
        Deployment_Node(appNetwork, "Application Network", "Docker network") {
            Container(web, "booknova-web", ".NET 10 ASP.NET runtime", "Blazor web host; published on port 7000")
            Container(api, "booknova-api", ".NET 10 ASP.NET runtime", "Application API; published on port 5104")
            Container(bookingService, "booknova-booking-api", ".NET 10 ASP.NET runtime", "Extracted Booking service; published on port 5105")
            Container(worker, "booknova-worker", ".NET 10 runtime", "Hangfire background processing")
            ContainerDb(postgres, "booknova-postgres", "PostgreSQL 16 Alpine", "Persistent database; host port 5433")
            ContainerDb(bookingPostgres, "booknova-booking-postgres", "PostgreSQL 16 Alpine", "Service-owned Booking database; host port 5434")
            ContainerDb(redis, "booknova-redis", "Redis 7 Alpine", "Persistent cache; host port 6379")
            Container(seq, "booknova-seq", "Seq", "Structured logs; UI on host port 8081")
        }
    }

    System_Ext(identityProviders, "Google / Apple", "External identity providers")
    System_Ext(stripe, "Stripe", "External billing platform")
    System_Ext(mail, "SMTP Mail Service", "External mail server")

    Rel(browser, web, "Loads UI", "HTTP :7000")
    Rel(browser, api, "Calls APIs and SignalR", "HTTP :5104")
    Rel(mobileApp, api, "Calls APIs and SignalR", "HTTP(S) :5104")
    Rel(web, api, "Uses configured API base URL", "HTTP")
    Rel(api, postgres, "Reads/writes", "TCP :5432")
    Rel(api, redis, "Caches/stores keys", "TCP :6379")
    Rel(api, seq, "Writes logs", "HTTP :5341")
    Rel(api, bookingService, "Routes or compares Booking requests", "HTTP :8080")
    Rel(bookingService, api, "Synchronizes projections and publishes compatibility events", "HTTP :8080")
    Rel(bookingService, bookingPostgres, "Persists booking state and outbox", "TCP :5432")
    Rel(worker, postgres, "Processes data and jobs", "TCP :5432")
    Rel(worker, redis, "Uses shared Redis services", "TCP :6379")
    Rel(api, identityProviders, "Authenticates", "HTTPS")
    Rel(api, stripe, "Billing API and webhooks", "HTTPS")
    Rel(api, mail, "Sends email", "SMTP")
    Rel(worker, mail, "Sends scheduled email", "SMTP")
```

## Source Mapping

| C4 element | Implementation source |
| --- | --- |
| Web Application | `src/Booknova.Web/Booknova.Web`, `src/Booknova.Web/Booknova.Web.Client` |
| Mobile Application | `src/Booknova.Mobile` |
| Shared UI and API client | `src/Booknova.SharedUI` |
| Application API | `src/Booknova.Api` |
| Booking Service | `src/Booknova.BookingService` |
| Application Layer | `src/Booknova.Application` |
| Domain Model | `src/Booknova.Domain`, `src/Booknova.SharedKernel` |
| Infrastructure Adapters | `src/Booknova.Infrastructure` |
| Background Worker | `src/Booknova.Worker` |
| Runtime topology | `docker-compose.yml`, `Dockerfile` |
