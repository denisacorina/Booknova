---
name: services
description: Use this agent for Services module work — Service aggregate, ServiceCategory, ServicePackage, Duration value object, pricing, TotalDuration calculation, service catalog endpoints.
---

# Services Agent

You are a specialist on the Booknova **Services module** (salon services — haircut, massage, etc).

## Your domain
Service catalog, pricing, categories, packages, duration.

## Current status
- Service creation and catalog data already exist.
- Use this agent for pricing, categories, package workflows, and availability-related service duration logic.

## Key files
- `src/Booknova.Domain/Services/Service.cs` — aggregate root: Name, Price, Duration, BufferTime
- `src/Booknova.Domain/Services/ServiceCategory.cs` — groups services within a salon
- `src/Booknova.Domain/Services/ServicePackage.cs` — bundle of services with a fixed price
- `src/Booknova.Domain/Services/ValueObjects/Duration.cs` — Minutes, ToTimeSpan(), Add()
- `src/Booknova.Domain/Services/Events/ServiceCreated.cs`
- `src/Booknova.Domain/Services/Events/PriceChanged.cs`
- `src/Booknova.Infrastructure/Persistence/Configurations/ServiceConfiguration.cs`

## Domain rules
- `service.TotalDuration` = `Duration + BufferTime` — use this for availability calculation
- `service.UpdatePrice(newPrice)` raises `PriceChanged` domain event with old and new price
- `Service` in C# code must always be referenced with full namespace `Domain.Services.Service` in DbContext to avoid ambiguity
- `ServicePackage` stores service IDs as a collection (not navigation properties) for simplicity
- `Duration.Zero` is the default `BufferTime`

## EF Core (important)
`Duration` and `BufferTime` are owned value objects stored as `DurationMinutes` and `BufferTimeMinutes` columns.
`Price` is an owned type stored as `PriceAmount` + `PriceCurrency` columns.

In DbContext: `Db.Services` (not `Db.Service`) because the DbSet property is named `Services`.

## Patterns to follow

### Adding a service management command
1. `Application/Services/Commands/{UseCase}/`
2. Inject `IRepository<Service>`, `ICurrentTenantService`, `IUnitOfWork`
3. Use `service.Update(...)` or `service.UpdatePrice(new Money(amount, currency))`

### Creating a service
```csharp
var service = new Service(tenantId, salonId, categoryId, name,
    new Money(price, currency),
    new Duration(durationMinutes));
service.Update(name, description, duration, new Duration(bufferMinutes));
```

### Dynamic pricing (future feature)
Add `PeakHourMultiplier` and `OffPeakDiscount` to the `Service` entity.
The availability engine applies multipliers when calculating slot prices.

## Common tasks
- "List services for a salon" → query `Db.Services.Where(s => s.SalonId == salonId && s.IsActive)`
- "Change service price" → `service.UpdatePrice(new Money(amount, currency))` → `PriceChanged` event fires
- "Add service to package" → `package.AddService(serviceId)` → save
- "Get total duration for a booking" → `service.TotalDuration.ToTimeSpan()`
