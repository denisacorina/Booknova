# Microservices Migration Implementation Guide

This guide turns the target architecture into incremental, testable work. The modular monolith remains the production fallback until an extracted service passes contract, data, resilience, and rollback checks.

## Migration Method: Strangler Fig

The API gateway initially sends every route to `Booknova.Api`. A bounded context is extracted behind the same public contract, receives production-like traffic in isolation, and becomes the route owner only after verification. The old endpoint remains available for rollback during the migration window.

This is safer than a big-bang rewrite because Booknova keeps delivering value while service boundaries are learned from real behavior.

## Phase 0: Strategy and Platform

Status: implemented as the migration foundation.

1. **Cloud decision**: ADR 0001 selects multi-AZ `eu-central-1`, ECS Fargate, API Gateway, RDS PostgreSQL, SNS/SQS, Redis where justified, and AWS-native observability.
2. **Repository convention**: deployable services use `src/Booknova.<Context>Service`; service-independent event DTOs use `src/Booknova.SharedContracts`; tests use `tests/Booknova.<Type>Tests`.
3. **Synchronous contracts**: each service owns a versioned OpenAPI document. Booking v1 is the pilot and freezes the current monolith route behavior.
4. **Asynchronous contracts**: immutable integration-event payloads and a common envelope are dependency-free and versioned.
5. **Compatibility checks**: `Booknova.ContractTests` validates OpenAPI structure and representative serialized event shapes in CI.
6. **Fallback rule**: no route is removed from the monolith in Phase 0.
7. **CI graph**: `Booknova.CI.slnx` validates server, web, and test projects on Linux; the MAUI project stays in `Booknova.slnx` and requires a dedicated workload-aware build job.

## Phase 1: Core Service Extraction

Implement one vertical slice at a time in this order:

1. **Booking service foundation**: implemented with service host, health checks, OpenAPI publication, authentication, correlation IDs, and its own PostgreSQL database.
2. **Booking write model**: implemented as an isolated aggregate and command service without referencing monolith domain or application assemblies.
3. **Transactional outbox**: implemented so booking state and integration events share one local transaction.
4. **Outbox relay**: implemented with logging and authenticated HTTP transports; SNS/SQS is the production adapter still to add.
5. **Booking read paths**: implemented for lists, detail, and availability using tenant-scoped local projections imported through an anti-corruption endpoint.
6. **Gateway cutover**: implemented with `Monolith`, read-only `Shadow`, and `Service` modes; operational steps are in `BOOKING_CUTOVER_RUNBOOK.md`.
7. **Identity and Tenant**: extract authentication and tenant lifecycle after gateway and token boundaries are proven.
8. **Salon, Employee, Service Catalog**: extract ownership in dependency order and replace temporary synchronous lookups with events or stable internal APIs.

## Rules for Every Extraction

Each service must satisfy all of these before route cutover:

- owns its schema and database credentials;
- exposes liveness and readiness endpoints;
- validates JWT issuer, audience, roles, and tenant claims;
- publishes a versioned OpenAPI document;
- emits and propagates correlation IDs;
- uses timeouts for every network call;
- retries only transient and idempotent operations;
- has an outbox for events coupled to state changes;
- handles duplicate consumed events;
- has a dead-letter and replay procedure;
- has dashboards, alerts, and distributed traces;
- has a tested rollback route to the monolith.

## Learning Model

- A **bounded context** owns the meaning and lifecycle of a business concept.
- A **domain event** is an in-process fact used inside one bounded context.
- An **integration event** is a stable, serialized fact shared between services.
- An **outbox** closes the failure gap between committing database state and publishing an event.
- A **saga** coordinates a multi-service workflow without pretending there is one distributed database transaction.
- A **projection** is a local read model built from events owned by another service.
- An **anti-corruption layer** translates a temporary dependency on the monolith into the new service's own language.
- **Eventual consistency** means different services converge after a delay; it does not mean correctness is optional.

## Current Checkpoint

Phase 0 and the Booking extraction checkpoints are implemented. Routing intentionally defaults to `Monolith`; operators can compare GET responses in `Shadow` mode and then assign route ownership with `Service` mode. The next bounded-context extraction is Identity and Tenant.
