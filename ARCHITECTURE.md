# Booknova — Architecture & Progress Log

> Written for learning purposes. Every decision is explained with the WHY,
> so you can build the mental model of a software architect.
> **Updated after every implementation session.**

---

## Current Status

| Phase | Name | Status | Date |
| ----- | ---- | ------ | ---- |
| 0 | Scaffold & Infrastructure | ✅ Done | 2026-05-09 |
| 1 | Domain Layer | ✅ Done | 2026-05-09 |
| 2 | Application Layer | ✅ Done | 2026-05-09 |
| 3 | Infrastructure Layer + EF Migrations | ✅ Done | 2026-05-09 |
| 4 | API Layer | ✅ Done | 2026-05-09 |
| 5 | SharedUI + Blazor Web | ✅ Done | 2026-05-09 |
| 6 | MAUI Mobile | ⏳ Pending | — |
| 7 | Worker Services (Hangfire) | ✅ Done | 2026-05-09 |
| 8 | Claude Code Agents | ✅ Done | 2026-05-09 |
| 9 | Calendar Booking Creation Slice | ✅ Done | 2026-05-09 |
| 10 | Tenant Context for Authenticated UI | ✅ Done | 2026-05-09 |
| 11 | Client Creation Flow | ✅ Done | 2026-05-09 |
| 12 | Development Database Login Setup | ✅ Done | 2026-05-09 |
| 13 | Google/Apple External Login Plumbing | ✅ Done | 2026-05-09 |
| 14 | Tenant Client List API | ✅ Done | 2026-05-09 |
| 15 | Employee & Service Setup Slice | ✅ Done | 2026-05-09 |
| 16 | Booking Operations UX Slice | ✅ Done | 2026-05-09 |
| 17 | Booking Lifecycle Management Slice | ✅ Done | 2026-05-09 |
| 18 | UI Polish — dialogs, search/filter, Reports redesign | ✅ Done | 2026-05-10 |
| 19 | Interface Segregation (ISP) Hardening | ✅ Done | 2026-05-10 |
| 20 | Employee Schedule Editor Hardening | ✅ Done | 2026-05-10 |

---

## What Was Built — Full Inventory

### Phase 0 — Scaffold & Infrastructure ✅

```text
SharedKernel/
  BaseEntity.cs            ← Id (Guid), CreatedAt, UpdatedAt, domain events list
  TenantEntity.cs          ← extends BaseEntity, adds TenantId
  AggregateRoot.cs         ← AggregateRoot + TenantAggregateRoot base classes
  IAggregateRoot.cs        ← marker interface
  IDomainEvent.cs          ← extends MediatR.INotification
  DomainEvent.cs           ← abstract record with EventId + OccurredAt
  ValueObject.cs           ← equality by value components

docker-compose.yml         ← PostgreSQL 16 + Redis 7 + Seq (local dev)
.github/workflows/ci.yml   ← build + unit + integration tests on push
Dockerfile                 ← multi-stage build for Booknova.Api
.claude/CLAUDE.md          ← project conventions for Claude Code
```

### Phase 1 — Domain Layer ✅

```text
Domain/
  Shared/ValueObjects/
    Money.cs               ← Amount + Currency, Add/Subtract/Multiply
    Email.cs               ← validated, lowercase, implicit string cast
    PhoneNumber.cs         ← non-empty, implicit string cast

  Identity/
    AppUser.cs             ← extends IdentityUser<Guid>, FirstName/LastName, IsActive
    AppRole.cs             ← extends IdentityRole<Guid>, role name constants
    RefreshToken.cs        ← Token, ExpiresAt, IsActive, Revoke()
    Events/UserRegistered, UserLoggedIn

  Tenants/
    Tenant.cs              ← AggregateRoot: Name, Slug, Subscriptions, Suspend/Activate
    TenantSubscription.cs  ← Plan, StartsAt, ExpiresAt, IsActive
    Enums/SubscriptionPlan ← Free, Starter, Pro, WhiteLabel
    Events/TenantCreated, TenantSuspended

  Salons/
    Salon.cs               ← TenantAggregateRoot: Name, Locations, AddLocation()
    SalonLocation.cs       ← Address, WorkingHours, SetWorkingHours(), MarkAsMain()
    WorkingHours.cs        ← Day, OpensAt, ClosesAt, IsOpen
    ValueObjects/Address   ← Street, City, Country, PostalCode
    Events/SalonCreated, SalonUpdated

  Employees/
    Employee.cs            ← TenantAggregateRoot: schedules, holidays, commission
    EmployeeSchedule.cs    ← per location+day, Breaks collection
    Break.cs               ← StartsAt/EndsAt within a schedule
    Holiday.cs             ← DateOnly + Note
    ValueObjects/Commission ← Percentage 0–100%, Commission.Default
    Events/EmployeeAdded, ScheduleUpdated

  Services/
    Service.cs             ← TenantAggregateRoot: Price, Duration, BufferTime, TotalDuration
    ServiceCategory.cs     ← Name, ColorHex, SortOrder
    ServicePackage.cs      ← bundle of service IDs with fixed price
    ValueObjects/Duration  ← Minutes, ToTimeSpan(), Duration.Zero
    Events/ServiceCreated, PriceChanged

  Bookings/
    Booking.cs             ← TenantAggregateRoot: full status machine (5 states)
    BookingSlot.cs         ← one service within a multi-service booking
    TemporaryHold.cs       ← 10-min reservation, Redis-backed TTL
    Enums/BookingStatus    ← Pending→Confirmed→Completed / Cancelled / NoShow
    ValueObjects/TimeSlot  ← Start/End UTC, Overlaps(), Duration
    Events/BookingCreated, BookingCancelled, BookingRescheduled

  Calendar/
    CalendarEntry.cs       ← visual entry: title, timeSlot, color, EntryType, Move()
    BlockedSlot.cs         ← blocks a time range for a salon/employee
    Enums/EntryType        ← Appointment, BlockedTime, BreakTime, Holiday
    ValueObjects/ColorCode ← #HEX, ColorCode.Default = #7C3AED
    Events/SlotBlocked, AppointmentMoved

  Clients/
    Client.cs              ← TenantAggregateRoot: VipLevel, NoShowCount, blacklist, notes
    ClientNote.cs          ← authored note attached to a client
    ClientPreference.cs    ← key-value preference store
    Enums/VipLevel         ← Regular, Silver, Gold, Platinum
    Events/ClientCreated, ClientTagged
```

### Phase 2 — Application Layer ✅

```text
Application/
  AssemblyMarker.cs        ← for MediatR + FluentValidation assembly scanning

  Common/Interfaces/
    ICurrentTenantService        ← TenantId (from X-Tenant-Id header), GetTenantIdOrThrow()
    ICurrentUserService          ← UserId, Email, Roles, IsAuthenticated
    ITokenService                ← GenerateAccessToken(), GenerateRefreshToken()
    IRepository<T>               ← GetById, Add, Update, Delete  (no GetAll — see ISP Decision 22)
    IUnitOfWork                  ← SaveChangesAsync()
    IBookingRepository           ← HasOverlapAsync(), GetByEmployeeAndDate(), GetBySalonAndDate(),
                                   GetByClient(), GetBySalonAndDateRange()
    IBookingJobRepository        ← extends IBookingRepository; adds GetUpcomingInWindow(),
                                   GetExpiredConfirmed() — injected only by Worker jobs
    ISalonRepository             ← GetBySlug(), GetByTenant()
    IEmployeeRepository          ← GetBySalon(), GetByUserId()
    IClientRepository            ← GetListAsync(), SearchAsync(), GetByEmail()
    IBookingNotificationService  ← SendBookingConfirmedAsync(), SendBookingCancelledAsync(),
                                   SendBookingReminderAsync()  — injected by Application event handlers
    IReportNotificationService   ← SendDailyReportAsync()  — injected only by Worker DailyReportJob

  Common/Behaviors/
    ValidationBehavior<,>  ← MediatR pipeline: validates before handler, returns Result.Invalid

  Identity/Commands/
    RegisterUser/          ← Command + Validator + Handler (UserManager, ITokenService)
    Login/                 ← Command + Validator + Handler (SignInManager, ITokenService)
  Identity/DTOs/
    TokenResponse          ← AccessToken, RefreshToken, ExpiresAt, UserId, Email, Roles

  Bookings/Commands/
    CreateBooking/         ← validates slot, checks overlap, creates Booking + BookingSlot
    CancelBooking/         ← loads booking, calls booking.Cancel(reason)
  Bookings/Queries/
    GetAvailableSlots/     ← loads schedule, walks timeline in 15-min increments, checks overlap

  Salons/Commands/
    CreateSalon/           ← Command + Validator + Handler
```

### Phase 3 — Infrastructure Layer ✅

```text
Infrastructure/
  AssemblyMarker.cs

  Persistence/
    AppDbContext.cs         ← IdentityDbContext<AppUser,AppRole,Guid>
                               • All 20+ DbSets
                               • SaveChangesAsync: dispatches domain events via IPublisher
                               • ApplyTenantFilters: HasQueryFilter on all TenantEntity types
    Configurations/
      BookingConfiguration  ← TimeSlot/Price as owned types, Status as string, indexes
      SalonConfiguration    ← Phone as owned type, cascade locations
      EmployeeConfiguration ← Commission + Phone owned, cascade schedules/holidays
      ClientConfiguration   ← Email + Phone owned, VipLevel as string
      ServiceConfiguration  ← Price/Duration/BufferTime as owned types

    Repositories/
      BaseRepository<T>     ← IRepository<T> implementation over DbContext.Set<T>
      BookingRepository     ← HasOverlapAsync (checks Start<End overlap), GetByEmployeeAndDate
      SalonRepository       ← GetByTenant(), GetBySlug()

  Services/
    CurrentTenantService    ← reads X-Tenant-Id header via IHttpContextAccessor
    CurrentUserService      ← reads sub/email/role claims from ClaimsPrincipal
    JwtTokenService         ← HS256 JWT, RandomNumberGenerator refresh token

  InfrastructureServiceExtensions.cs
    • AddDbContext (Npgsql)
    • AddIdentity<AppUser,AppRole> (EF stores, token providers)
    • AddStackExchangeRedisCache
    • AddScoped: IUnitOfWork, ICurrentTenantService, ICurrentUserService, ITokenService
    • AddScoped: IBookingRepository, ISalonRepository
```

### Phase 4 — API Layer ✅

```text
Api/
  Program.cs              ← Serilog, Infrastructure, MediatR+ValidationBehavior,
                             JWT auth, CORS, Swagger+Bearer, endpoint mapping
  Endpoints/
    AuthEndpoints.cs      ← POST /api/auth/register, POST /api/auth/login
    BookingEndpoints.cs   ← GET /api/bookings, GET /api/bookings/available-slots,
                             POST /api/bookings, DELETE /api/bookings/{id},
                             POST /api/bookings/{id}/status
    SalonEndpoints.cs     ← GET /api/salons, POST /api/salons,
                             GET /api/salons/{id}, PATCH /api/salons/{id}
    EmployeeEndpoints.cs  ← GET /api/employees?salonId=, POST /api/employees
    ServiceEndpoints.cs   ← GET /api/services?salonId=, POST /api/services
    ClientEndpoints.cs    ← GET /api/clients, POST /api/clients,
                             GET /api/clients/search?q=
  Hubs/
    BookingHub.cs         ← [Authorize] SignalR hub; JoinTenantGroup / LeaveTenantGroup
    BookingHubNotifier.cs ← IBookingHubNotifier impl; Clients.Group("tenant:{id}").SendAsync
  Middleware/
    TenantMiddleware.cs   ← validates X-Tenant-Id header for non-public paths (400 if missing)
  ResultExtensions.cs     ← maps Ardalis.Result → HTTP IResult
  appsettings.json        ← config schema (ConnectionStrings, Jwt, Seq, Cors, Email, Reports)
  appsettings.Development.json ← localhost dev values + Email SMTP (MailHog port 1025)
```

### Phase 5 — SharedUI + Blazor Web Dashboard ✅

```text
SharedUI/
  Theme/
    BooknovaTheme.cs         ← MudTheme: Primary #1E1B4B, Secondary #7C3AED, Accent #F59E8B
                               Typography: Plus Jakarta Sans (headings), Inter (body)
                               DrawerBackground #1E1B4B, AppbarBackground #FFFFFF
  Layout/
    AppLayout.razor          ← MudLayout shell: MudThemeProvider + MudDrawer + MudMainContent
                               Injects BooknovaTheme; toggles drawer on mobile
    AppSidebar.razor         ← MudNavMenu with 7 nav links + divider + active-class highlight
    AppTopBar.razor          ← MudAppBar (white, no elevation): menu toggle, notifications,
                               user avatar with dropdown (Profile / Settings / Sign out)
  Components/
    KpiCard.razor            ← Elevation=0 card: Title, Value, Icon (color+bg), Delta trend line
  Pages/
    Dashboard.razor          ← 4 KPI cards + Recent Bookings list + Today's Schedule panel
                               Calls GetSalonsAsync() → GetBookingsAsync(today) → computes KPIs
                               New Booking button opens NewBookingDialog
    Bookings.razor           ← MudDataGrid with date picker; "open" button on each row opens
                               BookingDetailsDialog (confirm / complete / no-show / cancel)
    Clients.razor            ← MudDataGrid wired to GetClientsAsync(); Add Client → NewClientDialog
    Employees.razor          ← Card grid wired to GetEmployeesAsync(); Add Employee → NewEmployeeDialog
    Services.razor           ← MudDataGrid wired to GetServicesAsync(); Add Service → NewServiceDialog
    Calendar.razor           ← 7-column week grid; 7 parallel GetBookingsAsync calls on navigation;
                               subscribes to SignalR BookingHub events to auto-refresh; New Booking button
    Settings.razor           ← Salon profile editor (name/description/website/phone/email);
                               calls PATCH /api/salons/{id}; Account card with sign-out; Plan card
  Components/
    NewBookingDialog.razor   ← Full booking wizard: salon→employee→service→date→slots→client→notes
    NewClientDialog.razor    ← first/last/email/phone form → POST /api/clients
    NewEmployeeDialog.razor  ← first/last/phone form → POST /api/employees
    NewServiceDialog.razor   ← name/category/duration/buffer/price → POST /api/services
    BookingDetailsDialog.razor ← shows booking detail; Confirm/Complete/NoShow/Cancel actions
    ConfirmDialog.razor      ← reusable yes/no confirmation prompt
  Services/
    BooknovaApiClient.cs     ← Typed HttpClient covering all API endpoints; DTOs; PatchAsync helper
                               GetSalonProfileAsync, UpdateSalonAsync; error-safe (try/catch null)
    BooknovaAuthHeaderHandler ← DelegatingHandler: attaches Bearer + X-Tenant-Id to every request
    IAuthStateService + AuthStateService ← JWT + localStorage + ClaimsPrincipal + TenantId
    BookingHubService        ← SignalR client singleton; StartAsync(token, tenantId);
                               OnBookingCreated / OnBookingCancelled / OnBookingStatusChanged events
  Auth/
    BooknovaAuthStateProvider ← extends AuthenticationStateProvider
  SharedUIServiceExtensions  ← AddSharedUIServices(apiBaseUrl):
                               AddHttpClient<IAuthStateService> + AddTransient<BooknovaAuthHeaderHandler>
                               AddHttpClient<BooknovaApiClient>.AddHttpMessageHandler<BooknovaAuthHeaderHandler>
                               AddSingleton<BookingHubService>

Web/
  App.razor                  ← Google Fonts (Plus Jakarta Sans + Inter), MudBlazor CSS/JS
  Program.cs                 ← AddMudServices(), AddAdditionalAssemblies for SharedUI pages
  Components/
    _Imports.razor           ← Added MudBlazor + SharedUI namespace usings
    Layout/MainLayout.razor  ← Thin pass-through (@Body only); layout set per-page via @layout
    Pages/Home.razor         ← Redirects / → /dashboard

Web.Client/
  Program.cs                 ← Added AddMudServices() for WASM side
  _Imports.razor             ← MudBlazor + SharedUI usings
  Booknova.Web.Client.csproj ← Added MudBlazor + SharedUI project reference
```

**Key fixes in this phase:**

- `Domain/Booknova.Domain.csproj` — added `<FrameworkReference Include="Microsoft.AspNetCore.App" />`
  so `AppUser : IdentityUser<Guid>` resolves. AppUser/AppRole live in Domain as a pragmatic compromise;
  moving them to Infrastructure would break Application layer references.
- `RegisterUserCommandHandler.cs` — fixed `Result.Error(string[])` → `Result.Error(new ErrorList(...))`
  for Ardalis.Result v8+ API change.
- Removed Bootstrap entirely; replaced with MudBlazor CSS/JS from `_content/MudBlazor/`.

---

### Phase 7 — Worker Services + Auth UI ✅

```text
Worker/
  Program.cs              ← Hangfire server, recurring job registration, Serilog
  Jobs/
    BookingReminderJob    ← every 5 min: sends 24h and 1h reminders (log stub → email/SMS later)
    NoShowMarkingJob      ← every 15 min: marks confirmed bookings >30 min past end as NoShow
    HoldCleanupJob        ← every 5 min: deletes expired TemporaryHold rows from DB
    DailyReportJob        ← 23:55 UTC: logs booking totals (stub for email/Slack webhook)

SharedUI/
  Services/
    IAuthStateService     ← Login(), Register(), Logout(), InitializeAsync(), IsAuthenticated
    AuthStateService      ← HttpClient + JS interop (localStorage) + JwtSecurityTokenHandler
  Auth/
    BooknovaAuthStateProvider  ← extends AuthenticationStateProvider, reads from IAuthStateService
  Layout/
    EmptyLayout.razor     ← theme-only layout (no sidebar/topbar) for Login and Register pages
  Pages/
    Login.razor           ← email + password form, show/hide toggle, error alert, MudBlazor UI
    Register.razor        ← first/last name + email + password + terms checkbox
  SharedUIServiceExtensions  ← AddSharedUIServices(apiBaseUrl) registers auth DI graph
  wwwroot/js/auth.js     ← localStorage helpers (setToken, getToken, removeToken)
```

**Architectural decisions in this phase:**

- **Hangfire over raw BackgroundService**: Hangfire adds job persistence (PostgreSQL), retries,
  cron expressions, and a dashboard. Raw `BackgroundService` loops have no observability or retry.
- **Jobs call repositories directly (not MediatR)**: Background jobs are infrastructure concerns
  running outside the HTTP request scope. They have no tenant context, so they bypass the global
  query filter with `IgnoreQueryFilters()` where needed.
- **Auth state in AuthenticationStateProvider (not cookies for JWT)**: Blazor Auto needs auth state
  to work in both WASM and SSR. JWT is stored in localStorage via JS interop and re-hydrated on
  `InitializeAsync()`. On SSR prerender, JS is unavailable — the try/catch silently skips it.
- **EmptyLayout for auth pages**: Login/Register have no sidebar or navigation. Separating the
  layout lets us apply the full theme (MudThemeProvider) without the shell chrome.

---

### Phase 8 — Claude Code Agents ✅

```text
.claude/
  CLAUDE.md               ← project overview, coding conventions, architecture summary
  agents/
    identity.md           ← auth flows, JWT, roles, permissions
    tenants.md            ← multi-tenancy, isolation, subscriptions
    salons.md             ← salon CRUD, locations, working hours
    employees.md          ← staff management, scheduling
    services.md           ← service catalog, pricing, duration
    booking.md            ← booking flow, availability engine, status machine
    calendar.md           ← real-time calendar, SignalR, drag-drop
    clients.md            ← client profiles, preferences, retention
    web.md                ← Blazor components, MudBlazor, design tokens
    mobile.md             ← MAUI screens, native features, BlazorWebView
```

---

### Phase 9 — Calendar Booking Creation Slice ✅

This phase continues the calendar implementation using the design-system and SDLC files as constraints:

- Calendar remains the core salon operator experience: fast week view, color-coded entries, low-friction booking creation.
- Booking creation follows the SDLC flow: salon → employee → service → date → available time → client → notes.
- Drag-and-drop and realtime updates are intentionally deferred because they require SignalR and rescheduling semantics.

```text
Application/
  Common/Interfaces/
    IServiceRepository              ← service-specific read contract

  Bookings/Queries/GetBookings/
    GetBookingsQuery                ← read model for calendar/day booking lists
    GetBookingsQueryHandler         ← composes booking + client + employee + service names

  Salons/Queries/GetSalons/
    GetSalonsQuery                  ← returns tenant salons with main location id

  Employees/Queries/GetEmployees/
    GetEmployeesQuery               ← returns active salon employees

  Services/Queries/GetServices/
    GetServicesQuery                ← returns active salon services for picker UI

  Clients/Queries/SearchClients/
    SearchClientsQuery              ← client lookup for booking creation

Infrastructure/
  Repositories/
    ServiceRepository               ← now implements IServiceRepository
    SalonRepository                 ← includes locations for MainLocationId

Api/
  Endpoints/
    BookingEndpoints                ← GET /api/bookings + available slots + create/cancel
    SalonEndpoints                  ← GET /api/salons
    EmployeeEndpoints               ← GET /api/employees?salonId=...
    ServiceEndpoints                ← GET /api/services?salonId=...
    ClientEndpoints                 ← GET /api/clients/search?q=...

SharedUI/
  Services/
    BooknovaAuthHeaderHandler       ← attaches JWT bearer token to BooknovaApiClient calls
    BooknovaApiClient               ← aligned booking DTOs with API contracts

  Components/
    NewBookingDialog.razor          ← reusable MudDialog booking flow

  Pages/
    Calendar.razor                  ← opens NewBookingDialog and refreshes week after success
```

Implementation notes:

- Read endpoints were implemented as MediatR queries instead of injecting `AppDbContext` into Minimal API handlers. This preserves Clean Architecture: API only translates HTTP to application use cases.
- `GetBookingsQueryHandler` currently composes display names through repositories. This is acceptable for the MVP calendar but should become a proper read model/projection when volume grows.
- `NewBookingDialog` is reusable because the same flow should be launched later from `/bookings`, dashboard quick actions, and mobile.
- `BooknovaAuthHeaderHandler` fixes a transport gap: the auth client stored the JWT, but the business API client did not attach it.
- Tenant context is still incomplete at product level. The backend expects `X-Tenant-Id`, but the UI does not yet have tenant selection/onboarding. This should be solved before relying on authenticated salon data in production.
- Validation passed on 2026-05-09: `dotnet build` for API, SharedUI, and Web host; `dotnet test` for UnitTests and IntegrationTests.

---

### Phase 10 — Tenant Context for Authenticated UI ✅

This phase fixes the main blocker left by Phase 9: authenticated UI calls needed a tenant context before tenant-filtered APIs could return real data.

```text
Domain/
  Identity/AppUser.cs
    TenantId                      ← nullable owner/workspace relationship for existing-user safety
    AssignTenant()                ← controlled state change; no public setter

Application/
  Common/Interfaces/
    ITenantRepository             ← tenant lookup by slug for registration

  Identity/RegisterUser/
    RegisterUserCommand           ← accepts optional BusinessName
    RegisterUserCommandHandler    ← creates Tenant + default Salon + main Location

  Identity/Login/
    LoginCommandHandler           ← self-heals legacy users without TenantId by creating a workspace

  Identity/DTOs/
    TokenResponse                 ← now returns TenantId to clients

Infrastructure/
  Persistence/Repositories/
    TenantRepository              ← tenant-specific repository implementation

  Services/
    JwtTokenService               ← emits `tenant_id` claim
    CurrentTenantService          ← resolves tenant from `X-Tenant-Id`, then JWT claim fallback

  Persistence/Migrations/
    AddUserTenantContext          ← adds nullable `AspNetUsers.TenantId` + index

SharedUI/
  Services/
    IAuthStateService             ← exposes TenantId
    AuthStateService              ← parses `tenant_id` from JWT
    BooknovaAuthHeaderHandler     ← sends `X-Tenant-Id` on business API calls

  Pages/
    Register.razor                ← captures business name for workspace/salon bootstrap
```

Implementation notes:

- Registration now creates three things in one onboarding path: user, tenant workspace, and first salon with a default main location.
- `TenantId` on `AppUser` is nullable because existing development users may already exist. Login creates a fallback workspace for those legacy users.
- The UI sends both bearer token and `X-Tenant-Id`. The backend can also resolve tenant from the JWT claim, but the explicit header keeps current repository/query-filter behavior clear.
- The default salon location uses placeholder address values. This is deliberately an onboarding bootstrap, not the final settings model.
- Validation passed on 2026-05-09: API build, Web host build, UnitTests, and IntegrationTests.

---

### Phase 11 — Client Creation Flow ✅

This phase removes the booking-flow blocker where a receptionist could search clients but could not create one when the client was new.

```text
Application/
  Clients/Commands/CreateClient/
    CreateClientCommand             ← first name, last name, optional email, optional phone
    CreateClientCommandValidator    ← required names, email format, max lengths
    CreateClientCommandHandler      ← creates tenant-scoped Client and prevents duplicate email

Api/
  Endpoints/
    ClientEndpoints                 ← POST /api/clients alongside GET /api/clients/search

SharedUI/
  Services/
    BooknovaApiClient               ← CreateClientAsync + CreateClientRequest

  Components/
    NewClientDialog.razor           ← reusable client creation modal
    NewBookingDialog.razor          ← can create/select a client without leaving booking flow

  Pages/
    Clients.razor                   ← Add Client button opens the reusable dialog
```

Implementation notes:

- Client creation is an Application command, not an inline API insert. This keeps validation, duplicate checks, tenant assignment, and persistence in the use-case layer.
- Email is optional, but when present it is checked for duplicates inside the current tenant scope through `IClientRepository.GetByEmailAsync`.
- `NewClientDialog` is reusable because clients can be created from booking, the Clients page, and later mobile/reception flows.
- The booking dialog immediately selects the newly created client, reducing operator friction.
- The Clients page still uses demo rows for its initial list. It now supports adding a real client into the visible grid, but the full list endpoint is still pending.
- Validation passed on 2026-05-09: API build, SharedUI build, Web host build, UnitTests, and IntegrationTests.

---

### Phase 12 — Development Database Login Setup ✅

This phase makes local development predictable by aligning API/Web URLs and creating a known development-only login.

```text
Api/
  appsettings.Development.json
    Cors.Origins                 ← includes Web launch URLs: https://localhost:7279 and http://localhost:5268

Web/
  appsettings.Development.json
    ApiBaseUrl                   ← points Web to https://localhost:7225, matching API launchSettings

Infrastructure/
  Persistence/DbSeeder.cs
    SeedDevelopmentUserAsync     ← creates development tenant, salon, location, and owner account
```

Development credentials:

```text
Email:    owner@booknova.dev
Password: Booknova123!
```

Implementation notes:

- The database is not embedded in the app. It expects PostgreSQL from `docker-compose.yml` or another local PostgreSQL server using `Host=localhost;Database=booknova;Username=booknova;Password=booknova_dev`.
- Migrations run automatically when the API starts through `DbSeeder.SeedAsync(app.Services)`.
- The development user is created only when `ASPNETCORE_ENVIRONMENT=Development`.
- The seeder creates roles first, then creates the demo tenant/salon/user so login immediately has tenant context.
- Docker is not currently available in the active shell (`docker` command not found). Install Docker Desktop or run PostgreSQL manually before starting the API.

---

### Phase 13 — Google/Apple External Login Plumbing ✅

This phase implements the provider-independent external-login pipeline while preserving Booknova's normal JWT + tenant model.

```text
Api/
  Booknova.Api.csproj
    Microsoft.AspNetCore.Authentication.Google
    Microsoft.AspNetCore.Authentication.OpenIdConnect
    Microsoft.AspNetCore.Authentication.JwtBearer 10.x

  Program.cs
    External cookie scheme          ← short-lived provider callback state
    Google scheme                   ← enabled only when configured
    Apple OpenID Connect scheme     ← enabled only when configured

  Endpoints/AuthEndpoints.cs
    GET /api/auth/external/{provider}
    GET /api/auth/external/callback

Application/
  Identity/Commands/ExternalLogin/
    ExternalLoginCommand            ← provider, provider user id, email, first/last name
    ExternalLoginCommandHandler     ← find/link/create user, ensure tenant/salon, issue TokenResponse
    ExternalLoginCommandValidator   ← required provider id + email validation

SharedUI/
  Pages/
    Login.razor                     ← Continue with Google/Apple buttons
    Register.razor                  ← Sign up with Google/Apple buttons
    ExternalLogin.razor             ← reads token fragment and stores JWT

  Services/
    IAuthStateService               ← SignInWithTokenAsync()
    AuthStateService                ← persists external-login JWT
    BooknovaApiClient               ← builds provider challenge URLs

  wwwroot/js/auth.js
    getLocationHash()               ← safe browser hash retrieval for token handoff
```

Provider configuration:

```json
"Authentication": {
  "ExternalLoginRedirectUrl": "https://localhost:7279/external-login",
  "Google": {
    "ClientId": "<google-client-id>",
    "ClientSecret": "<google-client-secret>"
  },
  "Apple": {
    "ClientId": "<apple-services-id>",
    "ClientSecret": "<generated-apple-client-secret>"
  }
}
```

Implementation notes:

- External auth does not bypass Booknova authorization. The provider only proves identity; Booknova still creates/links `AppUser`, assigns roles, ensures `Tenant`, and issues its own JWT.
- The API redirects the browser to `/external-login#access_token=...` so the token is not sent to the Web server as a query string.
- Provider schemes are only registered when credentials exist. In development, unconfigured providers return a clear `Provider not configured` response.
- Apple Sign In needs a generated client secret JWT. The current config expects that value in `Authentication:Apple:ClientSecret`; a later hardening step should generate/rotate it from Team ID, Key ID, and private key.
- Validation passed on 2026-05-09 on .NET 10: API build, Web host build, UnitTests, and IntegrationTests.
- NuGet still reports an advisory for `Microsoft.AspNetCore.DataProtection` transitively used by Redis-backed DataProtection. Version `10.0.6` was tested; the warning persists, so track the next patched 10.x release.

---

### Phase 14 — Tenant Client List API ✅

This phase removes the last demo-data dependency from the Clients page and moves client listing behind a tenant-scoped Application query.

```text
Application/
  Common/Interfaces/
    IClientRepository.GetListAsync        ← explicit client list repository contract

  Clients/Queries/GetClients/
    GetClientsQuery                       ← tenant-scoped client list use case
    GetClientsQueryHandler                ← maps Client aggregate data to ClientListDto

Infrastructure/
  Persistence/Repositories/
    ClientRepository.GetListAsync         ← ordered, capped client list query using tenant filters

Api/
  Endpoints/
    ClientEndpoints                       ← GET /api/clients

SharedUI/
  Services/
    BooknovaApiClient.GetClientsAsync     ← typed client method for list page

  Pages/
    Clients.razor                         ← loads real API data, shows VIP/no-show/blacklist fields
```

Implementation notes:

- The Clients page no longer seeds fake rows. It reads from `GET /api/clients`, which is protected by authorization and EF tenant query filters.
- The list query returns only fields needed by the current management table: name, contact, VIP level, no-show count, and blacklist status.
- Booking count and last visit remain placeholders because they require a booking-history projection. Adding ad-hoc joins inside the page would mix reporting concerns into the UI and slow down this slice.
- `ClientRepository.GetListAsync` caps the result at 500 records. This is acceptable for an MVP table; larger tenants should get server-side paging and search.

---

### Phase 15 — Employee & Service Setup Slice ✅

This phase turns two major setup screens from static mockups into real tenant-scoped workflows. A new salon owner can now create the staff and services needed before making bookings.

```text
Application/
  Common/Interfaces/
    ISalonRepository.GetWithLocationsAsync      ← loads salon with locations for default employee schedules
    IServiceCategoryRepository                  ← service-category lookup and creation contract

  Employees/Commands/CreateEmployee/
    CreateEmployeeCommand                       ← salon, first name, last name, optional phone
    CreateEmployeeCommandValidator              ← required salon/name rules
    CreateEmployeeCommandHandler                ← creates Employee and default weekday schedule

  Employees/Queries/GetEmployees/
    EmployeeDto                                 ← now includes phone and active status

  Services/Commands/CreateService/
    CreateServiceCommand                        ← salon, name, category, duration, price, buffer, description
    CreateServiceCommandValidator               ← validates operational pricing/duration bounds
    CreateServiceCommandHandler                 ← creates category if needed, then creates service

  Services/Queries/GetServices/
    ServiceDto                                  ← now includes category name and active status

Infrastructure/
  Persistence/Repositories/
    SalonRepository.GetWithLocationsAsync       ← includes salon locations
    ServiceCategoryRepository                   ← tenant-filtered category lookup/read model support

Api/
  Endpoints/
    EmployeeEndpoints                           ← POST /api/employees
    ServiceEndpoints                            ← POST /api/services

SharedUI/
  Components/
    NewEmployeeDialog.razor                     ← reusable employee creation dialog
    NewServiceDialog.razor                      ← reusable service creation dialog

  Pages/
    Employees.razor                             ← real salon lookup, employee list, create flow
    Services.razor                              ← real salon lookup, service list, create flow

  Services/
    BooknovaApiClient                           ← CreateEmployeeAsync and CreateServiceAsync
```

Implementation notes:

- Creating an employee now assigns a default Monday-Friday 09:00-17:00 schedule for the salon's main location. This is intentionally opinionated so the employee can immediately participate in availability calculations.
- Creating a service creates or reuses a `ServiceCategory` by name. This avoids forcing a separate category-management screen before the user can create their first service.
- Employee roles are still displayed as `Staff` because the domain does not yet model positions/specialties. Adding a role enum prematurely would create fake precision.
- Service prices are currently stored as USD from the setup dialog. Currency should become a tenant/salon setting before international launch.
- The Employees and Services pages both resolve the first salon from `GET /api/salons`. Multi-salon switching is a separate UX problem and should be solved once multi-location management exists.
- Validation passed on 2026-05-09 on .NET 10: API build and Web host build. Full tests were run after this phase.

---

### Phase 16 — Booking Operations UX Slice ✅

This phase connects the existing booking use case to the operational pages where salon staff actually work.

```text
SharedUI/
  Components/
    NewBookingDialog.razor            ← accepts InitialDate in addition to InitialSalonId
    ConfirmDialog.razor               ← reusable confirmation dialog for destructive UI actions

  Pages/
    Bookings.razor                    ← New Booking button opens booking flow for selected date
                                      ← Cancel action confirms, calls API, and refreshes table
    Dashboard.razor                   ← New Booking quick action opens booking flow for today
                                      ← dashboard reloads KPIs and schedule after booking creation
```

Implementation notes:

- Booking creation was already implemented technically, but it was only reachable from the Calendar page. This phase exposes it from `/bookings` and `/dashboard`, which are higher-frequency operator entry points.
- `NewBookingDialog.InitialDate` keeps the dialog context-aware. Opening from `/bookings` uses the selected booking-table date; opening from dashboard uses today.
- Cancellation is available only for `Pending` and `Confirmed` bookings. Completed, cancelled, and no-show bookings are historical states and should not be cancelled again.
- `ConfirmDialog` was added instead of relying on `IDialogService.ShowMessageBox` because the installed MudBlazor version in this project does not expose that helper.
- Pages refresh their own read models after successful create/cancel. This keeps the UI consistent without adding SignalR yet.
- Validation passed on 2026-05-09 on .NET 10: Web host build. Full API/test validation was run after this phase.

---

### Phase 17 — Booking Lifecycle Management Slice ✅

This phase adds booking status transitions to the product, turning bookings from static calendar records into operational workflow items.

```text
Application/
  Bookings/Commands/UpdateBookingStatus/
    UpdateBookingStatusCommand              ← booking id + target status
    UpdateBookingStatusCommandValidator     ← allows Confirmed, Completed, NoShow
    UpdateBookingStatusCommandHandler       ← calls Booking.Confirm/Complete/MarkNoShow

Api/
  Endpoints/
    BookingEndpoints                        ← POST /api/bookings/{id}/status

SharedUI/
  Services/
    BooknovaApiClient                       ← UpdateBookingStatusAsync + success-aware CancelBookingAsync

  Components/
    BookingDetailsDialog.razor              ← booking detail view + lifecycle actions

  Pages/
    Bookings.razor                          ← row action opens detail dialog and refreshes after changes
```

Implementation notes:

- Status changes are handled by the `Booking` aggregate, not by directly setting enum values. This preserves the booking state machine: Pending → Confirmed → Completed/NoShow, and Pending/Confirmed → Cancelled.
- The API accepts a target status string, but the Application validator restricts it to the supported transitions exposed by the product.
- Invalid state transitions return conflict/error results instead of silently mutating data.
- `BookingDetailsDialog` is intentionally read/action focused. Rescheduling is shown as deferred because it requires a dedicated availability-checked move workflow, not just editing a date field.
- `CancelBookingAsync` now returns success/failure, allowing UI actions to show errors instead of assuming the backend accepted the operation.
- Validation passed on 2026-05-09 on .NET 10: API build, Web host build, UnitTests, and IntegrationTests.

---

### Phase 18 — UI Polish: Dialogs, Search/Filter, Reports Redesign ✅

```text
SharedUI/
  Pages/
    Services.razor        ← search bar + status filter (All/Active/Inactive) + category filter pills
                            ApplyFilter() builds _filtered dict mirroring _grouped; toggling a
                            category filter clears it on second click
    Employees.razor       ← search bar + status filter; _visibleEmployees derived from _employees
    Bookings.razor        ← status filter chip bar; _allBookings source list, _bookings = filtered view
    Clients.razor         ← search + VIP/Active/Blacklisted filters + sort + client-side pagination
                            _allRows → _filtered → _pageRows slice (PageSize = 12)
    Reports.razor         ← full redesign: 6 KPI cards (Revenue, Avg Value, Completion Rate, Bookings,
                            Missed, Daily Avg); revenue chart with Y-axis labels + gridlines;
                            top-services ranked list with share-of-total bars; SVG donut chart for
                            booking status breakdown; gradient performance summary bar
    ForgotPassword.razor  ← @page "/forgot-password" on EmptyLayout; two-state (form / success)
    Settings.razor        ← profile save wired to UpdateProfileAsync()

  Components/
    All dialogs           ← mobile bottom-sheet CSS: mud-dialog-container align-items:flex-end,
                            border-radius:24px 24px 0 0, 92dvh max height
                            TitleContent with gradient icon + dynamic title in each dialog
                            Action buttons: flex layout, 44px height, 12px border-radius

  wwwroot/app.css (Web)   ← @media (max-width:700px) bottom-sheet rules
  wwwroot/app.css (MAUI)  ← always-on bottom-sheet rules (no media query needed)
```

---

### Phase 19 — Interface Segregation (ISP) Hardening ✅

Three concrete violations were identified and corrected. No behavior changed — only the interface boundaries.

```text
Application/Common/Interfaces/

  IRepository<T>
    BEFORE: GetById, GetAll, Add, Update, Delete
    AFTER:  GetById, Add, Update, Delete
    WHY:    GetAllAsync was called by nobody and pretended unbounded table scans are a normal
            operation. Removed from the interface and base implementation. Specific repositories
            add their own scoped list methods (e.g. IClientRepository.GetListAsync).

  IBookingRepository  (trimmed)
    BEFORE: ... + GetUpcomingInWindowAsync, GetExpiredConfirmedAsync
    AFTER:  application-only methods only
    WHY:    Two methods were job-infrastructure concerns leaked into the Application contract.
            Event handlers and command handlers that inject IBookingRepository must not
            accidentally call job-scheduling queries.

  IBookingJobRepository  (NEW — extends IBookingRepository)
    + GetUpcomingInWindowAsync
    + GetExpiredConfirmedAsync
    WHY:    Separate interface that only the Worker project injects. Pattern: Extension Interface.
            BookingRepository implements IBookingJobRepository, which transitively satisfies
            IBookingRepository — one concrete class, two properly scoped contracts.

  INotificationService  (split — file now holds only shared payload records/enums)
    BEFORE: SendBookingConfirmedAsync, SendBookingCancelledAsync,
            SendBookingReminderAsync, SendDailyReportAsync
    AFTER → IBookingNotificationService: Confirmed + Cancelled + Reminder
         → IReportNotificationService:  DailyReport

Infrastructure/
  EmailNotificationService  ← now implements both IBookingNotificationService
                               and IReportNotificationService
  InfrastructureServiceExtensions
    ← registers IBookingNotificationService, IReportNotificationService, IBookingJobRepository

Application/
  BookingCreatedHandler   ← injects IBookingNotificationService (not the old fat interface)
  BookingCancelledHandler ← injects IBookingNotificationService

Worker/
  BookingReminderJob  ← injects IBookingJobRepository + IBookingNotificationService
  NoShowMarkingJob    ← injects IBookingJobRepository
  DailyReportJob      ← injects IReportNotificationService
```

---

### Phase 20 — Employee Schedule Editor Hardening ✅

The Employees page already opened `EmployeeDetailDialog`, and that dialog already exposed a weekly schedule editor. The important implementation work was hardening the backend path so edits replace the real persisted schedule instead of operating on a partially loaded aggregate.

```text
Application/Common/Interfaces/
  IEmployeeRepository
    + GetWithScheduleAsync(employeeId)
    WHY: schedule edits must load the Employee aggregate with Schedules, Breaks, and Holidays.

Infrastructure/Persistence/Repositories/
  EmployeeRepository
    + GetWithScheduleAsync()
    WHY: BaseRepository.GetByIdAsync uses FindAsync and does not include child collections.

Application/Employees/Commands/UpdateEmployeeSchedule/
  UpdateEmployeeScheduleCommandHandler
    BEFORE: loaded Employee with GetByIdAsync
    AFTER:  loads Employee with GetWithScheduleAsync
    WHY: Employee.SetSchedule replaces an existing day only when the existing schedule is present
         in the aggregate collection.

  UpdateEmployeeScheduleCommandValidator
    + validates employee id, day names, time parsing, and end-after-start ranges.

Application/Employees/Commands/UpdateEmployee/
  UpdateEmployeeCommandHandler
    + also loads schedules before returning EmployeeDto, preserving schedule data after profile saves.

SharedUI/
  Components/EmployeeDetailDialog.razor
    Existing weekly schedule editor remains the user-facing entry point.

Tests/
  EmployeeScheduleTests
    + verifies add, replace, and clear semantics on the Employee aggregate.
```

**Architectural rule:** aggregate methods that depend on child collections require repositories that load those children explicitly. A generic `GetById` is fine for simple scalar changes, but it is not safe for aggregate operations whose correctness depends on current children being present.

---

## Architectural Decisions — Explained for Learning

### Decision 1: Modular Monolith, not Microservices

All modules live in one process but with strict internal boundaries.
Microservices add: separate deployments, service discovery, distributed tracing, network latency, and DevOps complexity that would kill a solo developer's velocity.

**Architect's rule:** Start modular monolith. Extract to microservices only when you have a proven scaling bottleneck AND a team large enough to manage multiple repos. (Shopify, Stack Overflow, and GitHub all scaled this way for years.)

---

### Decision 2: Clean Architecture — Dependency Direction

```text
SharedKernel ← Domain ← Application ← Infrastructure ← Api
```

Inner layers never depend on outer layers. Domain has zero references to EF Core, MediatR, or HTTP. Application defines interfaces; Infrastructure implements them.

**Why this matters for an architect:** If tomorrow PostgreSQL becomes too expensive and you move to MongoDB, you only rewrite `AppDbContext` and the repositories. The domain rules and use cases stay untouched.

---

### Decision 3: Owned Types in EF Core (Value Objects)

Value objects like `Money`, `TimeSlot`, `Duration`, `Address` are stored as owned types — their columns live inside the parent entity's table.

```csharp
builder.OwnsOne(s => s.Price, m => {
    m.Property(p => p.Amount).HasColumnName("PriceAmount").HasPrecision(18, 2);
    m.Property(p => p.Currency).HasColumnName("PriceCurrency").HasMaxLength(3);
});
```

**Why:** No JOIN needed to get a service's price. The price columns live in the `Services` table. Reads are fast and the schema is clean.

**Trade-off:** You can't query a value object independently (e.g., no `SELECT * FROM Prices`). Acceptable for most cases.

---

### Decision 4: Domain Events dispatched after SaveChanges

```csharp
// In AppDbContext.SaveChangesAsync:
var domainEvents = ChangeTracker.Entries<BaseEntity>()
    .SelectMany(e => e.Entity.DomainEvents).ToList();
var result = await base.SaveChangesAsync(ct);
foreach (var domainEvent in domainEvents)
    await publisher.Publish(domainEvent, ct); // fired AFTER commit
```

**Why after, not before:** If you publish events before the DB write, a crash between the publish and the write leaves the system in an inconsistent state (event fired, data not saved). Publishing after ensures the data exists before anyone reacts to the event.

**Trade-off:** If the event handler itself fails, it's not retried automatically. For critical handlers (send SMS, schedule job), use Hangfire outbox pattern later.

---

### Decision 5: CQRS — Commands vs Queries

- **Commands** go through the full pipeline: validation → business rules → DB write → domain events
- **Queries** can bypass the domain model entirely and read directly from the DB (faster)

In `GetAvailableSlotsQueryHandler`, there's no domain entity instantiation — we load raw data and calculate slots from it. This is intentional: reads don't need the full business logic machinery.

---

### Decision 6: Global Multi-Tenant Query Filters

```csharp
builder.Entity<Salon>().HasQueryFilter(e => e.TenantId == currentTenant.TenantId);
```

This EF Core feature injects a `WHERE TenantId = @tenantId` clause into every query automatically. No developer can accidentally forget to filter by tenant — it's enforced at the ORM level.

**How to bypass (admin only):** `dbContext.Salons.IgnoreQueryFilters().ToList()`

---

### Decision 7: Ardalis.Result instead of throwing exceptions

Handlers return `Result<T>` instead of throwing exceptions for expected failures:

```csharp
if (hasOverlap) return Result.Conflict("The selected time slot is no longer available");
```

**Why:** Exceptions are expensive (stack unwind) and their use for control flow is an anti-pattern. `Result<T>` makes the success/failure path explicit in the method signature. The `ResultExtensions` class in the API maps result status to HTTP codes automatically.

---

### Decision 8: Application Queries for Dashboard/Calendar Reads

The new read endpoints are not direct EF Core queries inside `Booknova.Api`. Each route sends a MediatR query:

```csharp
var result = await sender.Send(new GetBookingsQuery(salonId, date));
return result.ToHttpResult();
```

**Why:** Minimal APIs should stay thin. They should know about HTTP, auth, and route shape; they should not own business/read composition logic.

**Trade-off:** This creates more files than direct `DbContext` access. The benefit is maintainability: when calendar reads need caching, projections, SignalR payload reuse, or permissions, the changes stay in Application/Infrastructure instead of spreading through endpoints.

---

### Decision 9: Reusable Booking Dialog, not Page-Specific Markup

`NewBookingDialog.razor` is a component instead of inline markup inside `Calendar.razor`.

**Why:** Booking creation is not calendar-only. It will be reused by the bookings page, dashboard quick actions, and mobile shell. A reusable component prevents divergent booking flows.

**Architect's rule:** If a workflow can be launched from multiple screens and has real business meaning, make it a component/use case boundary early. If it is purely local presentation, keep it inline.

---

### Decision 10: Tenant Context Comes from Auth, not Manual User Input

The UI now derives `TenantId` from the JWT `tenant_id` claim and sends it as `X-Tenant-Id` on API calls.

**Why:** Tenant context is security-sensitive. UFsers should not type or choose arbitrary tenant IDs. The authenticated identity owns the tenant relationship, and the UI only forwards the tenant it received from the backend.

**Trade-off:** Multi-tenant staff who belong to multiple businesses will need a membership model later. The current `AppUser.TenantId` is correct for the first product slice: one salon owner account owns one workspace.

---

### Decision 11: Registration Bootstraps a Workspace

Registration now creates a `Tenant`, a default `Salon`, and a main `SalonLocation`.

**Why:** The dashboard and calendar cannot work with only a user account. They need a tenant boundary for isolation and at least one salon/location for bookings.

**Trade-off:** The default location has placeholder address data. This keeps onboarding short and moves detailed profile completion to a Settings page, which is the correct UX boundary for non-critical metadata.

---

### Decision 12: Client Creation Is Reusable and Tenant-Scoped

Client creation now lives behind `CreateClientCommand` and a reusable `NewClientDialog`.

**Why:** A client can be created from multiple workflows: reception desk, booking dialog, client management, and mobile. Duplicating this form per page would create inconsistent validation and operator experience.

**Business rule:** A client belongs to the current tenant. The user does not send a tenant ID in the request body; the command takes tenant context from `ICurrentTenantService`.

**Trade-off:** The current uniqueness check is email-based only. Phone-based duplicate detection and fuzzy matching should be added later because salon client data often has missing or shared emails.

---

### Decision 13: Social Login Uses Provider Identity, then Booknova JWT

Google and Apple login/register are implemented as external identity providers that map back to a normal `AppUser`, `Tenant`, and JWT.

**Why:** The rest of Booknova is JWT-based and tenant-scoped. Social auth should only replace password verification; it should not create a parallel user model.

Required provider setup:

- Google: OAuth client ID and client secret from Google Cloud Console.
- Apple: Services ID, Team ID, Key ID, private key, and allowed redirect URI from Apple Developer.

Implemented flow:

```text
User clicks Google/Apple
→ API starts provider challenge
→ provider redirects back to API callback
→ API finds, links, or creates AppUser
→ API ensures Tenant + Salon bootstrap
→ API issues the same TokenResponse used by password login
→ API redirects to /external-login#access_token=...
→ UI stores JWT and TenantId as usual
```

**Architectural rule:** Never trust provider profile data as authorization. Provider auth proves identity; Booknova still decides tenant membership, roles, and permissions.

---

### Decision 14: .NET 10 Baseline

Booknova targets .NET 10 across API, Application, Domain, Infrastructure, SharedKernel, SharedUI, Web, Worker, and tests.

**Why:** The user explicitly chose .NET 10, and the environment has .NET 10 SDK/runtime installed. The project should not drift back to .NET 9.

**Engineering rule:** Once the target framework is .NET 10, framework packages should also be kept on compatible 10.x versions. This avoids accidental runtime/API mismatches, especially around authentication, Identity, EF Core, and Blazor.

---

### Decision 15: List Pages Use Read Models, Not Demo Data

The Clients page now consumes a dedicated `GetClientsQuery` read model instead of hard-coded rows.

**Why:** Demo data is useful for visual scaffolding, but it becomes harmful once authentication and tenant filtering exist. Real list pages must prove that the API, token, tenant context, repository, and UI all work together.

**Trade-off:** The first list model is intentionally narrow. Booking count and last visit are not included until a proper booking-history/read-projection exists.

**Architectural rule:** A page should not invent business facts. If the UI displays a field, that field should come from an application read model designed for that screen.

---

### Decision 16: Setup Flows Should Create Usable Defaults

Employee creation creates a default weekday schedule instead of only inserting a staff profile.

**Why:** In this product, an employee without a schedule is not bookable. A technically valid but operationally unusable employee would confuse users and make the calendar appear broken.

**Trade-off:** Default schedules are a shortcut. Real scheduling needs an editor for location-specific days, breaks, holidays, and exceptions.

**Architectural rule:** When a workflow is required before another core workflow can function, create a complete minimum usable state, not just a database row.

---

### Decision 17: Categories Are Created Inline During Service Setup

The service setup dialog accepts a category name and creates the category if it does not exist.

**Why:** Category management is secondary. Blocking service creation on a separate category screen slows onboarding and increases implementation surface too early.

**Trade-off:** This can create near-duplicates such as `Hair` and `Hair Services`. Later, category management should add rename/merge tools and normalized uniqueness.

**Architectural rule:** For MVP onboarding, optimize for completing the critical path. Add administrative refinement tools once real usage exposes the needed controls.

---

### Decision 18: Reuse Business Dialogs Across Entry Points

`NewBookingDialog` is now used by Calendar, Bookings, and Dashboard.

**Why:** Booking creation is one business workflow, not three page-specific workflows. Reusing the dialog keeps validation behavior, client creation, availability lookup, and API calls consistent.

**Trade-off:** A shared dialog needs contextual parameters like initial salon and date. That is still cleaner than duplicating booking forms across pages.

**Architectural rule:** When multiple screens start the same use case, parameterize one workflow component instead of copying UI logic.

---

### Decision 19: Refresh Read Models Before Real-Time Infrastructure

After create/cancel, pages reload their local read model from the API.

**Why:** Reloading is deterministic, simple, and correct for the MVP. SignalR should be added when there are multiple simultaneous operators and real-time collaboration matters.

**Trade-off:** Reloads are less efficient than pushing a single delta. The benefit is lower complexity and fewer consistency bugs while the domain is still moving.

**Architectural rule:** Prefer explicit read refreshes first. Add event push infrastructure only when the product needs live multi-user updates.

---

### Decision 20: State Transitions Belong in the Aggregate

Booking status changes call `Booking.Confirm()`, `Booking.Complete()`, and `Booking.MarkNoShow()`.

**Why:** A booking status is not just a UI label. It represents business state. If handlers set `Status` directly, every use case would need to remember which transitions are legal.

**Trade-off:** This creates more command files than a generic update endpoint. The benefit is correctness: illegal transitions fail in one place.

**Architectural rule:** When a value controls business behavior, mutate it through domain methods, not public setters or generic patch endpoints.

---

### Decision 21: Rescheduling Is Separate from Status Changes

The booking details dialog does not include a quick date/time edit.

**Why:** Rescheduling must check employee availability, service duration, overlaps, and existing holds. Treating it as a simple update would bypass the core booking safety rules.

**Trade-off:** Users need one more workflow for rescheduling. That is acceptable because moving a booking has higher correctness requirements than confirming or completing it.

**Architectural rule:** If an edit must re-run business invariants, model it as its own use case.

---

### Decision 22: Interface Segregation — Three Patterns Applied

**Problem:** Interfaces were accumulating methods that not all consumers needed, violating the I in SOLID.

**Pattern 1 — Deletion (`IRepository<T>.GetAllAsync`):**
The simplest fix. A method that no handler called was removed from the contract. `GetAllAsync` was on the base interface, meaning every repository silently advertised unbounded table scans as a safe operation. Specific repositories that genuinely need a list already expose their own scoped method (e.g. `GetListAsync` on `IClientRepository`). Removed it from both the interface and the base implementation.

**Pattern 2 — Extension Interface (`IBookingJobRepository`):**
When a subset of consumers (Worker jobs) needs extra capability but the rest (Application handlers) should not see it, extend the base interface rather than splitting it. `IBookingJobRepository : IBookingRepository` adds the two job-only queries. One concrete class (`BookingRepository`) implements the extended interface. Workers inject `IBookingJobRepository`; Application handlers keep injecting `IBookingRepository` and cannot accidentally call job queries.

```text
IBookingRepository          ← Application depends on this
    ↑
IBookingJobRepository       ← only Worker depends on this
    ↑
BookingRepository (impl)    ← one class, satisfies both
```

**Pattern 3 — Role-based Split (`INotificationService`):**
When a single interface serves two conceptually separate consumers, split along the consumer boundary. Booking event handlers care about client-facing booking notifications. The DailyReportJob cares about operator-facing summaries. These are different roles. `IBookingNotificationService` and `IReportNotificationService` let each consumer declare exactly what it needs. `EmailNotificationService` implements both — `implements` does not mean "one interface per class"; it means each class should implement only the interfaces it truly is.

**Architect's rule:** Fat interfaces are usually a sign that you named the interface after the implementation (`INotificationService` = "the thing that sends emails") instead of after the consumer's need (`IBookingNotificationService` = "what event handlers need to notify clients about bookings").

---

## Deployment Path

```text
Now (building):    docker compose up → PostgreSQL + Redis + Seq locally
Beta testing:      Railway free tier ($0, ~500 hours/month)
Launch:            Fly.io ($5–10/month, Europe regions, Docker native)
Growth:            Fly.io vertical scale → separate Worker instance
```

**Never start with Azure/AWS/GCP** — their free tiers expire after 12 months and base costs jump to $50–200/month. Fly.io and Railway are built for predictable pricing.

---

## What to Build Next

| Priority | Task |
| -------- | ---- |
| 🔴 High | Phase 6: MAUI — MauiProgram.cs + BlazorWebView + Firebase push notifications + QR check-in |
| 🔴 High | Rescheduling flow — move booking to new slot (re-run availability check before moving) |
| 🟡 Medium | Client booking history — show all past/upcoming bookings per client in a detail view |
| 🟡 Medium | Refresh token flow — silent token renewal before expiry in AuthStateService |
| 🟡 Medium | Hangfire dashboard auth — DashboardAuthorizationFilter requiring Admin JWT role |
| 🟡 Medium | Google/Apple OAuth credentials — wire real provider credentials and callback URLs |
| 🟢 Low | Email HTML templates — replace plain-text bodies with styled Razor email templates |
| 🟢 Low | Service edit / deactivate — inline edit row or dedicated dialog in Services page |
