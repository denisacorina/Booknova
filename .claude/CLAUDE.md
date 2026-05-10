# Booknova — Project Overview for Claude Code

## What is Booknova
Multi-tenant SaaS for beauty/wellness businesses (salons, barbershops, spas).
Booking platform + marketplace + white-label infrastructure.

## Current Implementation Status
- Core platform, domain, application, infrastructure, API, SharedUI, worker jobs, and most feature slices are already implemented.
- The repo’s consolidated record of completed work lives in [COMPLETED_WORK_CHECKLIST.md](COMPLETED_WORK_CHECKLIST.md).
- MAUI mobile is still the main pending product phase.
- When adding new work, extend the existing feature surfaces instead of recreating them.

## Architecture
- **Pattern**: Modular Monolith + Clean Architecture + DDD
- **Backend**: ASP.NET Core 9 Minimal APIs
- **Frontend**: Blazor Auto (server + WASM)
- **Mobile**: .NET MAUI Blazor Hybrid
- **DB**: PostgreSQL via EF Core 9 + Npgsql
- **Cache**: Redis (StackExchange.Redis)
- **Realtime**: SignalR (BookingHub)
- **Jobs**: Hangfire (PostgreSQL backend)
- **Logging**: Serilog → Seq
- **CQRS**: MediatR 14
- **Validation**: FluentValidation (MediatR pipeline behavior)
- **Mapping**: Mapster

## Solution Layout
```
src/
  Booknova.SharedKernel/     ← BaseEntity, TenantEntity, AggregateRoot, ValueObject, IDomainEvent
  Booknova.Domain/           ← All domain entities, value objects, enums, events (pure C#, no EF)
  Booknova.Application/      ← CQRS handlers, repository interfaces, ICurrentTenantService
  Booknova.Infrastructure/   ← EF Core DbContext, repositories, JWT, Redis, Hangfire
  Booknova.Api/              ← Minimal API endpoints, middleware, DI wiring
  Booknova.SharedUI/         ← Razor Class Library, MudBlazor components (shared by Web + Mobile)
  Booknova.Web/              ← Blazor Auto web app
  Booknova.Mobile/           ← .NET MAUI Blazor Hybrid
  Booknova.Worker/           ← Hangfire background jobs
tests/
  Booknova.UnitTests/
  Booknova.IntegrationTests/
```

## Dependency Direction (NEVER break this)
```
SharedKernel ← Domain ← Application ← Infrastructure ← Api
```
Domain never imports Infrastructure or Application.
Application never imports Infrastructure or EF Core.

## Domain Module Structure
Each module lives under `src/Booknova.Domain/{Module}/`:
```
{Module}/
  {Entity}.cs               ← aggregate root or entity
  ValueObjects/             ← module-specific value objects
  Enums/                    ← enums for this module
  Events/                   ← domain events (records)
```
Shared value objects (Money, Email, PhoneNumber) live in `Domain/Shared/ValueObjects/`.

## Coding Conventions

### Entities
- Inherit from `TenantAggregateRoot` (tenant-scoped aggregate root), `AggregateRoot` (non-tenant), or `TenantEntity` (child entity within a tenant aggregate).
- All properties have `private set` — state changes only via methods.
- EF Core parameterless constructor must be `protected`.
- Raise domain events via `AddDomainEvent(new SomeEvent(...))`.

### Value Objects
- Inherit from `ValueObject` in SharedKernel.
- Immutable (no setters).
- Validate in constructor, throw `ArgumentException` on invalid input.
- Implement `GetEqualityComponents()`.

### Domain Events
- `record` types inheriting from `DomainEvent`.
- Carry only the data needed by handlers (IDs + key fields).

### Application Layer (CQRS)
- One folder per use case: `Application/{Module}/Commands/{UseCase}/` or `Application/{Module}/Queries/{UseCase}/`.
- Each folder has: `{UseCase}Command.cs`, `{UseCase}CommandHandler.cs`, `{UseCase}CommandValidator.cs`.
- Commands/Queries return `Result<T>` (Ardalis.Result).
- Handlers receive repository interfaces + `ICurrentTenantService` + `ICurrentUserService` via constructor injection.
- Never inject DbContext directly into handlers.

### Infrastructure
- EF Core configurations in `Infrastructure/Persistence/Configurations/`.
- One `IEntityTypeConfiguration<T>` class per entity.
- Repositories in `Infrastructure/Persistence/Repositories/`.
- All infrastructure services registered via `InfrastructureServiceExtensions.AddInfrastructure()`.

### API
- Minimal API endpoints grouped in static extension classes: `Api/Endpoints/{Module}Endpoints.cs`.
- Each file has a `MapXxxEndpoints(this WebApplication app)` extension method.
- Return `Results<Ok<T>, NotFound, BadRequest<ProblemDetails>>` typed results.
- Tenant resolved from `X-Tenant-Id` header via `TenantMiddleware`.

## Multi-Tenancy
- All tenant-scoped entities inherit `TenantEntity` (has `TenantId`).
- EF Core global query filter applied in `AppDbContext.OnModelCreating` for every `TenantEntity`-derived type.
- `ICurrentTenantService.TenantId` is resolved from the `X-Tenant-Id` request header.

## Design Tokens (for UI work)
| Token | Value |
|---|---|
| Primary | #1E1B4B |
| Secondary | #7C3AED |
| Accent | #F59E8B |
| Background | #FAFAFB |
| Font Primary | Plus Jakarta Sans |
| Font Secondary | Inter |

## Key Files
- `src/Booknova.Infrastructure/Persistence/AppDbContext.cs`
- `src/Booknova.Infrastructure/InfrastructureServiceExtensions.cs`
- `src/Booknova.Application/Common/Behaviors/ValidationBehavior.cs`
- `src/Booknova.Api/Program.cs`
- `docker-compose.yml`
