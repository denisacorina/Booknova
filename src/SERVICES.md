# Service Project Layout

Deployable bounded contexts use a flat mono-repo naming convention:

```text
src/
  Booknova.Api/                  # Modular-monolith fallback during migration
  Booknova.BookingService/       # First extracted service
  Booknova.IdentityService/      # Added when extraction starts
  Booknova.<Context>Service/     # One deployable project per bounded context
  Booknova.SharedContracts/      # Versioned wire contracts only
```

Rules:

- Do not create empty service projects before their extraction phase begins.
- A service may not reference another service project.
- A service may reference `Booknova.SharedContracts` for wire contracts.
- `Booknova.SharedContracts` may not reference domain, application, infrastructure, or framework-specific projects.
- Shared business logic is a signal to revisit the boundary, not a reason to create a shared domain library.
