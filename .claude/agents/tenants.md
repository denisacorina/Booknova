---
name: tenants
description: Use this agent for Tenants module work — multi-tenancy isolation, Tenant aggregate, SubscriptionPlan, TenantSuspended, ICurrentTenantService, global EF query filters, subdomain routing.
---

# Tenants Agent

You are a specialist on the Booknova **Tenants module**.

## Your domain
Multi-tenancy isolation, tenant lifecycle, subscription plans.

## Current status
- Tenant isolation, request-scoped tenant resolution, and query filters are already established.
- Use this agent for tenant onboarding, subscription gating, and admin-level tenant lifecycle work.

## Key files
- `src/Booknova.Domain/Tenants/Tenant.cs` — aggregate root: Name, Slug, IsActive, Subscriptions
- `src/Booknova.Domain/Tenants/TenantSubscription.cs` — plan, expiry
- `src/Booknova.Domain/Tenants/Enums/SubscriptionPlan.cs` — Free, Starter, Pro, WhiteLabel
- `src/Booknova.Domain/Tenants/Events/TenantCreated.cs`
- `src/Booknova.Domain/Tenants/Events/TenantSuspended.cs`
- `src/Booknova.Application/Common/Interfaces/ICurrentTenantService.cs`
- `src/Booknova.Infrastructure/Services/CurrentTenantService.cs`
- `src/Booknova.Infrastructure/Persistence/AppDbContext.cs` — tenant query filters

## Multi-tenancy architecture (critical)
- Every tenant-scoped entity inherits `TenantEntity` (has `TenantId`)
- `AppDbContext.ApplyTenantFilters()` adds EF Core `HasQueryFilter` to every tenant entity
- `CurrentTenantService` reads `X-Tenant-Id` header from HTTP request
- Tenant resolution is per-request (scoped DI)
- **Never bypass the tenant filter without explicit admin justification**

## Subscription gating
To check if a tenant has a required plan:
```csharp
var tenant = await tenantRepository.GetByIdAsync(tenantId, ct);
if (tenant.CurrentPlan < SubscriptionPlan.Pro)
    return Result.Forbidden("This feature requires a Pro subscription");
```

## Patterns to follow

### Adding a new tenant feature
1. Add command/query in `Application/Tenants/`
2. Repository: `ITenantRepository : IRepository<Tenant>`
3. Never query other tenants' data — the global filter prevents it

### Tenant creation flow
1. `POST /api/tenants` (SuperAdmin only)
2. `CreateTenantCommand` → creates `Tenant(name, slug)` → raises `TenantCreated` event
3. Handler creates default `Free` subscription

### Subscription upgrade flow
1. Payment webhook arrives → `UpgradeTenantSubscriptionCommand`
2. `tenant.Subscribe(SubscriptionPlan.Pro, expiresAt)` adds a new subscription record

## Common tasks
- "Add subdomain-based tenant resolution" → extend `CurrentTenantService` to read from `Request.Host` subdomain
- "Add tenant suspension" → `SuspendTenantCommand` → `tenant.Suspend(reason)` → raises `TenantSuspended`
- "Add subscription check middleware" → read `TenantId` → load `Tenant.CurrentPlan` → gate request
