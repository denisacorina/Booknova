# Booknova Microservices Architecture Plan

## Purpose

This document defines the microservices strategy for Booknova and lays out the service catalog, data architecture, integration patterns, API surface, OpenAPI structure, and C4-style architecture views. The goal is to move from the existing modular monolith to a cloud-native, AWS-based microservices architecture with Romania-first availability, strong consistency where needed, and event-driven integration.

## Objectives

- Keep a mono-repo for the migration phase
- Use AWS as the primary cloud provider with Romania-first placement for compute and network
- Design each service around a bounded context and a single data owner
- Use REST/OpenAPI for public APIs, and gRPC for high-throughput internal service-to-service queries where appropriate
- Adopt CQRS, event-driven integration, outbox, and saga patterns selectively
- Use Postgres as the primary transactional store, with Redis caches and specialized read stores where needed
- Separate command/write and query/read models for services with heavy read workloads
- Provide a clear OpenAPI structure for each service and the overall gateway

## Target Cloud Architecture

- AWS Region: use multi-AZ `eu-central-1` as the current deployable baseline; treat Romania-first as a measured latency and EU-residency goal, and re-evaluate Bucharest placement if AWS introduces it
- Service deployment: EKS/ECS or AWS App Runner for each microservice
- API Gateway: AWS API Gateway or custom gateway service for external routing, auth, and OpenAPI aggregation
- Event bus: Amazon SNS/SQS or Amazon MSK for async integration
- Transactional data: Amazon RDS PostgreSQL (one database per service), optionally Aurora PostgreSQL for shared tenancy and high availability
- Cache: Amazon ElastiCache Redis for hot lookups and session caching
- Search/read-store: Amazon OpenSearch or PostgreSQL read replica for marketplace/search workloads
- Background processing: separate worker service(s) consuming event queues and executing sagas
- Observability: AWS X-Ray, CloudWatch logs/metrics, Prometheus/Grafana if EKS

## Service Catalog

| Service | Responsibility | Public API | DB | Cache | Integration | Patterns |
|---|---|---|---|---|---|---|
| Identity & Tenant | Login, registration, refresh tokens, tenant context, roles, user profile | `/api/auth/*`, `/api/users/me`, `/api/tenants/*` | Postgres | Redis for session claims | Publishes `UserRegistered`, `TenantCreated`, `TenantActivated` | CQRS, Outbox, Saga for tenant signup |
| Salon | Salon metadata, locations, working hours, offers | `/api/salons`, `/api/salons/{id}/offers` | Postgres | Redis CDN cache for salon metadata | Publishes `SalonUpdated`, `LocationChanged` | CQRS, Outbox |
| Employee | Employees, schedules, holidays, promotions | `/api/employees`, `/api/employees/{id}/schedule` | Postgres | Redis for availability cache | Publishes `EmployeeScheduleChanged` | CQRS, Outbox |
| Service Catalog | Service definitions, categories, packages | `/api/services` | Postgres | Redis for cached price/duration | Publishes `ServiceUpdated`, `ServiceCategoryChanged` | CQRS, Outbox |
| Booking | Create/cancel/reschedule bookings, slot availability, booking lifecycle | `/api/bookings`, `/api/bookings/available-slots` | Postgres write model; query DB for read models | Redis for slot availability and recent booking queries | Publishes `BookingCreated`, `BookingCancelled`, `BookingRescheduled`, `BookingConfirmed` | CQRS, Outbox, Saga |
| Client | Client profile, notes, preferences, discovery | `/api/clients`, `/api/client/profile`, `/api/client/discovery` | Postgres | Redis for client profile and preference cache | Publishes `ClientCreated`, `ClientUpdated` | CQRS, Outbox |
| Billing & Payments | Checkout, subscription, invoices, webhooks | `/api/billing/checkout`, `/api/billing/portal`, `/api/billing/webhook` | Postgres | Redis for payment session state | Publishes `PaymentSucceeded`, `PaymentFailed` | Saga, Outbox |
| Notification | Device tokens, delivery, preferences, reminders | `/api/notifications`, `/api/notifications/preferences` | Postgres | Redis for device tokens and pref cache | Consumes booking/payment/client events; publishes `NotificationSent` | Event-driven, Outbox |
| Loyalty | Wallets, referrals, rewards, rebooking candidates | `/api/loyalty/*` | Postgres | Redis for balances | Consumes bookings/referrals; publishes `RewardIssued` | Event-driven, Outbox |
| Marketplace | Salon discovery, promotions, last-minute slots | `/api/marketplace/*` | Search store / Postgres read model | Redis or search cache | Consumes service, salon, booking, promotion events | Event-driven |
| Reporting & Audit | Reports, revenue, retention, audit trails | `/api/reports/*`, `/api/audit-logs` | Analytics store / Postgres read replica | Cache report results | Consumes many events | Event-driven |
| Admin | Tenant moderation, country tax, admin dashboard | `/api/admin/*` | Postgres | Optional cache for dashboard | Publishes admin events | CQRS |
| White-label | Tenant theming, branding, settings | `/api/white-label/*` | Postgres | Redis for tenant config | Publishes `WhiteLabelSettingsChanged` | CQRS, Outbox |
| Academy | Courses, enrollments, applications, payments | `/api/academy/*` | Postgres | Cache course catalog | Publishes `CourseCreated`, `EnrollmentCreated` | CQRS, Outbox, Saga for enrollment/payment |
| Import & Migration | Data import sessions, rollback, CSV/XLS ingestion | `/api/import/*` | Postgres | None | Publishes `ImportSessionCompleted`, `ImportSessionFailed` | Saga |
| Worker / Jobs | Background tasks, reminders, retries, long-running flows | None public; consumes event bus | Postgres / queue state | Redis for lock coordination | Consumes all domain events | Saga, Event Consumers |

## Service Implementation Strategy

### 1. Identity & Tenant Service

- Domain: users, roles, tenant onboarding, external auth, refresh tokens
- API: REST via `/api/auth`, `/api/users`, `/api/tenants`
- Data: Postgres, one service-owned database
- Pattern: CQRS command model for registration/login and query model for user/tenant details
- Cache: Redis for user claim/session caching, rate-limiting state
- Integration:
  - Publishes `UserRegistered`, `UserLoggedIn`, `TenantCreated`, `TenantSuspended`
  - Consumed by Billing, Notification, Admin, Notification, Client
- Outbox: yes, to guarantee event delivery for user/tenant lifecycle
- Saga: required for tenant signup that spans tenant creation, default salon creation, billing setup, and welcome notifications

### 2. Salon Service

- Domain: salon profile, locations, working hours, offers
- API: REST via `/api/salons`, `/api/salons/search`, `/api/salons/{id}/offers`
- Data: Postgres with salon ownership and location details
- Cache: Redis cache for active salon metadata and location search results
- Integration:
  - Publishes `SalonCreated`, `SalonUpdated`, `SalonLocationChanged`, `SalonOfferCreated`
  - Consumed by Marketplace, Booking, Reporting, Notification
- Outbox: yes
- Query model: may maintain a materialized view for `GetSalonById` and `GetSalonOffers`

### 3. Employee Service

- Domain: employees, shifts, schedules, holidays, promotions
- API: REST via `/api/employees`, `/api/employees/{id}/schedule`, `/api/employees/{id}/holidays`
- Data: Postgres
- Cache: Redis for employee availability windows and schedule snapshots
- Integration:
  - Publishes `EmployeeCreated`, `EmployeeScheduleChanged`, `EmployeeStatusChanged`, `EmployeePromotionChanged`
  - Consumed by Booking, Reporting, Marketplace
- Outbox: yes
- gRPC candidate: `EmployeeAvailabilityService` for Booking service if slot computation requires low-latency internal query

### 4. Service Catalog Service

- Domain: services, categories, packages, pricing
- API: REST via `/api/services`, `/api/services/categories`, `/api/services/packages`
- Data: Postgres
- Cache: Redis for service definitions and computed `TotalDuration`
- Integration:
  - Publishes `ServiceCreated`, `ServiceUpdated`, `ServiceCategoryUpdated`
  - Consumed by Booking, Marketplace, Reporting
- Outbox: yes
- Read pattern: use a cached read model for fast service lookups while booking

### 5. Booking Service

- Domain: bookings, availability, rescheduling, advance payments, booking lifecycle working with employees/services/clients
- API: REST via `/api/bookings`, `/api/bookings/available-slots`, `/api/bookings/{id}/status`, `/api/bookings/{id}/reschedule`
- Data:
  - Primary write store in Postgres
  - Query/read store for bookings and slot availability; can be Postgres read replica or separate query database
- Cache: Redis for available slot windows, employee-day availability, recently updated booking list
- Integration:
  - Publishes `BookingCreated`, `BookingCancelled`, `BookingRescheduled`, `BookingStarted`, `BookingCompleted`, `BookingNoShow`, `AdvancePaymentReceived`
  - Consumes `EmployeeScheduleChanged`, `ServiceUpdated`, `SalonUpdated`, `ClientUpdated`, `PaymentSucceeded`, `PaymentFailed`
- Patterns:
  - CQRS for command handling and read queries
  - Event-driven architecture for downstream consumers
  - Outbox for booking lifecycle events
  - Saga for booking workflows that involve payment, notification, loyalty accrual, and marketplace state
  - Functional programming style in domain logic: pure slot calculations, immutable value objects, side-effects isolated to repositories/adapters

### 6. Client Service

- Domain: client profiles, notes, preferences, portal-specific discovery, returning client logic
- API: REST via `/api/clients`, `/api/clients/search`, `/api/client/profile`, `/api/client/discovery`
- Data: Postgres
- Cache: Redis for profile lookups, preference values, returning client query results
- Integration:
  - Publishes `ClientCreated`, `ClientUpdated`, `ClientNoteAdded`, `ClientPrefChanged`
  - Consumed by Booking, Loyalty, Notification, Marketing
- Outbox: yes
- Query model: support large client search and returning-client queries via a dedicated read store if needed

### 7. Billing & Payments Service

- Domain: checkout, subscriptions, invoices, Stripe integration, webhooks
- API: REST via `/api/billing/checkout`, `/api/billing/portal`, plus webhook endpoint `/api/billing/webhook`
- Data: Postgres for billing state, invoices, subscription records
- Cache: Redis for payment session state and subscription plan metadata
- Integration:
  - Publishes `PaymentInitiated`, `PaymentSucceeded`, `PaymentFailed`, `SubscriptionCreated`, `SubscriptionUpdated`
  - Consumes `BookingCreated`, `TenantCreated`, `ClientCreated`, `RefundRequested`
- Patterns:
  - Saga for payment and booking confirmation workflows
  - Outbox for reliable event publishing after payment persistence
  - Event-driven when webhook events arrive from Stripe
- Communication:
  - Booking service may call Billing service synchronously for checkout; asynchronous compensation via events when the payment completes

### 8. Notification Service

- Domain: email, SMS, push notifications, reminders, device token management, preferences
- API: REST via `/api/notifications`, `/api/notifications/preferences`, `/api/notifications/test-dispatch`
- Data: Postgres for notification history and preferences
- Cache: Redis for device tokens, disabled channels, rate-limiting state
- Integration:
  - Consumes `BookingCreated`, `BookingCancelled`, `PaymentSucceeded`, `ClientUpdated`, `ReferralCreated`, `RewardIssued`
  - Publishes `NotificationSent`, `NotificationFailed`
- Patterns:
  - Event-driven consumer service
  - Outbox for its own notification result events if other services need them
- Implementation:
  - Use an adapter layer for push, email, SMS providers
  - Keep business logic pure in notification rules and template selection

### 9. Loyalty Service

- Domain: wallet points, referrals, rebooking incentives, reward redemptions
- API: REST via `/api/loyalty/wallet`, `/api/loyalty/referrals`, `/api/loyalty/redeem`
- Data: Postgres for wallets, referral state, reward balance
- Cache: Redis for wallet balance and reward eligibility
- Integration:
  - Consumes `BookingCompleted`, `ClientCreated`, `ReferralCreated`, `PaymentSucceeded`
  - Publishes `PointsAdded`, `RewardRedeemed`, `RebookingCandidateCreated`
- Patterns:
  - Event-driven read model updates
  - Outbox for reward events
- Saga: moderate; use sagas if reward issuance spans booking, client and billing events

### 10. Marketplace Service

- Domain: discovery, last-minute slots, promotions, salon discovery
- API: REST via `/api/marketplace/discovery`, `/api/marketplace/last-minute-slots`, `/api/marketplace/promotions`
- Data: search store / materialized read model; likely OpenSearch or Postgres read DB
- Cache: search result cache and promotion listings
- Integration:
  - Consumes `SalonUpdated`, `ServiceUpdated`, `EmployeeScheduleChanged`, `BookingCreated`, `BookingCancelled`
  - Publishes `MarketplacePromotionCreated`
- Patterns:
  - Event-driven projection materialization
  - No direct write model for live bookings; use events to update availability and promotions

### 11. Reporting & Audit Service

- Domain: dashboards, revenue, retention, audit logs
- API: REST via `/api/reports`, `/api/audit-logs`
- Data: analytics store; can be a dedicated reporting PostgreSQL instance or OLAP database
- Cache: report result cache and precomputed dashboard views
- Integration:
  - Consumes events from Booking, Billing, Salon, Employee, Client, Loyalty, Marketplace
- Patterns:
  - Event-driven read model generation
  - No write-side API except audit actions
  - Reports built as projections; eventual consistency is acceptable

### 12. Admin Service

- Domain: tenant moderation, global configuration, country tax, administrative dashboards
- API: `/api/admin/*`
- Data: Postgres
- Cache: admin dashboard metrics and tax values
- Integration:
  - Publishes `TenantModerated`, `CountryTaxUpdated`
  - Consumes core events for metrics and moderation workflows
- Patterns:
  - CQRS for admin queries and commands

### 13. White-label Service

- Domain: tenant branding, localization, styling configuration
- API: `/api/white-label/*`
- Data: Postgres
- Cache: tenant theme config in Redis
- Integration:
  - Publishes `WhiteLabelSettingsChanged`
  - Consumed by the front-end gateway and tenant UI services
- Patterns:
  - CQRS, Outbox

### 14. Academy Service

- Domain: course catalog, applications, enrollment, payments
- API: `/api/academy/*`
- Data: Postgres
- Cache: course catalog and enrollment status
- Integration:
  - Publishes `CourseCreated`, `EnrollmentSubmitted`, `ApplicationReviewed`, `ApplicationPaymentCompleted`
  - Consumes `PaymentSucceeded`
- Patterns:
  - CQRS, Outbox, Saga for enrollment/payment flows

### 15. Import & Migration Service

- Domain: data import sessions, validation, rollback, file uploads
- API: `/api/import/*`
- Data: Postgres and possibly object storage for import files
- Cache: none required
- Integration:
  - Publishes `ImportStarted`, `ImportCompleted`, `ImportRolledBack`
- Patterns:
  - Saga to orchestrate multi-step import and rollback
  - Event-driven audit trail

### 16. Worker / Jobs Service

- Domain: scheduled reminders, retry processing, long-running workflows, async event handling
- Public API: none, internal only
- Data: Postgres for job state if necessary; queue state may live in SQS
- Cache: Redis for leader election and coordination
- Integration:
  - Consumes events from all services
  - May publish saga commands and compensation events
- Patterns:
  - Event consumers, saga orchestrator, outbox if it writes job events to DB
  - Could be implemented as multiple workers or a single orchestrator service

## Data Architecture

- Each service owns its own Postgres database; no cross-service schema sharing
- Read models live in the same Postgres instance or an optimized query store, depending on scale
- Cache hot reads in Redis
- Use an asynchronous projection layer for marketplace and reporting
- Use database-level transactions within a service only; cross-service updates happen with events or sagas

## Integration Patterns

### Event-driven integration

- Every service publishes domain events to an event bus after its own transaction commits
- Domain events are the primary mechanism for cross-service state propagation
- Use an outbox table in each service database to guarantee atomic event persistence + domain write
- Event consumers project read models or trigger actions in other services

### Outbox pattern

- Required for all services that publish events in the same transaction as state changes
- Example services: Booking, Identity, Salon, Employee, Service Catalog, Billing, Client, Loyalty, White-label, Academy
- Implement outbox as a transactional table and a background dispatcher/bridge to SNS/SQS or Kafka

### Saga orchestration

- Required when a workflow spans services and must maintain business consistency
- Candidate workflows:
  - Booking creation + payment + notification + loyalty accrual
  - Tenant signup + billing setup + initial salon/employee bootstrap
  - Subscription purchase + activation + tenant provisioning
  - Import session run + rollback
  - Academy enrollment + payment + course access
- Saga implementation options:
  - Orchestrator service using stateful workflows in the Worker/Jobs service
  - Choreography via events for simpler flows
- Prefer orchestrator if the workflow has multiple compensation steps and clear rollback requirements

### Communication style

- External clients: REST over API Gateway
- Internal service-to-service queries:
  - Prefer event-driven asynchronous integration for state propagation
  - Use gRPC for low-latency internal queries where direct lookup is required (e.g. Booking -> Employee availability, Booking -> Service price, Booking -> Client eligibility)
  - Use REST for external/partner APIs and administrative operations

## OpenAPI Structure

- Each service owns its own OpenAPI spec, versioned and published at `/openapi/v1/swagger.json`
- API gateway aggregates service specs and exposes a central developer portal
- Naming conventions:
  - Path prefix = service name or resource family, e.g. `/api/bookings`, `/api/employees`, `/api/loyalty`
  - Request/response schemas named by operation and resource, e.g. `CreateBookingRequest`, `BookingSummaryResponse`
- Example OpenAPI layout:
  - `src/Booknova.BookingService/openapi/bookings-v1.yaml`
  - `src/Booknova.IdentityService/openapi/auth-v1.yaml`
  - `docs/openapi/index.md` links to all services
- Use contract tests in CI to validate API compatibility across services

## C4 Architecture Views

### C4 Context Diagram

Actors:
- Salon Owner / Manager
- Employee
- Client
- Admin
- Mobile App
- Web Dashboard
- Third-party payment provider

Primary systems:
- API Gateway
- Identity & Tenant Service
- Booking Service
- Salon Service
- Employee Service
- Service Catalog Service
- Client Service
- Billing & Payments Service
- Notification Service
- Loyalty Service
- Marketplace Service
- Reporting & Audit Service
- Admin Service
- White-label Service
- Academy Service
- Import/Migration Service
- Worker / Job Orchestrator
- Event Bus (SNS/SQS or MSK)

### C4 Container Diagram

For the core Booking service:

- Container: Booking API (REST)
- Container: Booking Command Handlers
- Container: Booking Query Handlers / Read Model
- Container: Booking Repository
- Container: Booking Outbox
- Container: Postgres booking database
- Container: Redis cache
- Container: Event bus publisher
- External systems: Identity service, Employee service, Service Catalog service, Payment service, Notification service

### C4 Component Diagram for Booking Service

Components:
- `CreateBookingCommandHandler`
- `CancelBookingCommandHandler`
- `RescheduleBookingCommandHandler`
- `GetAvailableSlotsQueryHandler`
- `BookingAggregate` / domain model
- `BookingRepository`
- `AvailabilityProjectionRepository`
- `BookingOutboxDispatcher`
- `IntegrationEventPublisher`
- `EventConsumer` for schema/schedule updates

### C4 Component Diagram for Worker/Jobs

Components:
- `SagaOrchestrator`
- `BookingSagaHandler`
- `PaymentSagaHandler`
- `NotificationDispatcher`
- `OutboxRelay`
- `RetryPolicyManager`

## Service Dependency Map

- API Gateway -> Identity, Booking, Salon, Employee, Service Catalog, Client, Billing, Notification, Loyalty, Marketplace, Reporting, Admin, White-label, Academy, Import
- Booking -> Identity (auth metadata), Employee (availability), Service Catalog (prices/duration), Client (client status), Billing (payment), Notification (notification trigger), Loyalty (reward accrual)
- Client -> Booking, Loyalty, Notification
- Loyalty -> Booking, Client, Billing
- Marketplace -> Salon, Employee, Service Catalog, Booking
- Reporting -> all domain services
- Worker -> event bus, Booking, Billing, Notification, Loyalty

## Implementation Roadmap

Implementation details and checkpoint status are maintained in [`microservices/IMPLEMENTATION_GUIDE.md`](microservices/IMPLEMENTATION_GUIDE.md). Cloud decisions are recorded as ADRs rather than left as assumptions in this target-state plan.

### Phase 0: Strategy & Platform
- Finalize service catalogue and public API surface
- Define OpenAPI conventions and contract testing rules
- Establish mono-repo project layout: one folder per service plus shared contracts
- Decide on AWS deployment pattern and Romania-first placement

### Phase 1: Core service extraction
- Extract Identity & Tenant Service
- Extract Booking Service
- Extract Salon Service
- Extract Employee Service
- Extract Service Catalog Service
- Keep existing monolith as fallback and integrate services gradually

### Phase 2: Customer-facing expansion
- Extract Client Service
- Extract Billing & Payments Service
- Extract Notification Service
- Extract Loyalty Service
- Add marketplace read model and promotions support

### Phase 3: Operational and platform services
- Extract Reporting & Audit Service
- Extract Admin Service
- Extract White-label Service
- Extract Academy Service
- Extract Import/Migration Service
- Build Worker / Saga orchestration service

### Phase 4: Stabilize and optimize
- Add caching and read-store optimizations
- Harden outbox and event bus delivery
- Implement gRPC internal paths where needed
- Add observability, tracing, and health checks
- Conduct availability and failover testing for Romania-first deployment

## Availability & Resilience

- Use multi-zone service deployment inside Bucharest local zone if available
- If managed DB is not available locally, replicate between Bucharest compute and nearby EU region
- Use ElastiCache Redis with Multi-AZ replication
- Deploy API Gateway and edge layer in a Bucharest zone and fallback region
- Add readiness/liveness probes to all services
- Use circuit breakers and retry patterns in service-to-service communication

## Notes on Implementation Style

- Prefer functional domain methods for state transitions: domain invariants handled in pure functions or aggregate methods
- Keep side effects in adapters: repositories, event publishers, external API clients
- Use immutable request and event DTOs
- Prefer small service boundaries aligned to business capability, not technology
- Keep each service responsible for its own schema and versioning

## Appendix: Example OpenAPI Structure

- `GET /api/bookings`
- `GET /api/bookings/available-slots`
- `POST /api/bookings`
- `DELETE /api/bookings/{id}`
- `PATCH /api/bookings/{id}/reschedule`
- `POST /api/auth/login`
- `POST /api/auth/register`
- `GET /api/salons`
- `GET /api/employees`
- `POST /api/loyalty/wallet`
- `POST /api/billing/checkout`
- `GET /api/marketplace/discovery`
- `GET /api/reports/summary`

> Each service must provide a complete OpenAPI document in YAML/JSON, including request/response models, security schemes, and tags.
