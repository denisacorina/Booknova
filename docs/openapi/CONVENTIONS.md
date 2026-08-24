# Booknova OpenAPI and Contract Conventions

## Why Contracts Come First

During a strangler migration, the modular monolith and an extracted service may both serve traffic. A stable contract lets the gateway switch a route between them without forcing the Web and Mobile clients to change at the same time.

OpenAPI describes synchronous HTTP contracts. Integration-event records in `Booknova.SharedContracts` describe asynchronous contracts. Neither contract package may reference a service's domain or persistence projects.

## File Layout

- Each service owns `src/Booknova.<Context>Service/openapi/<resource>-v<major>.json`.
- JSON is the canonical repository format because the contract test suite validates it with the .NET standard library.
- A running service publishes the matching document at `/openapi/v1/swagger.json`.
- `docs/openapi/index.md` is the human-readable contract catalog.

## HTTP Rules

- Public paths start with `/api/` and use plural resource nouns.
- Every operation has a globally unique, stable `operationId`.
- Every operation declares at least one tag and one response.
- JSON properties use `camelCase`.
- Identifiers use UUID strings.
- Instants use ISO 8601 timestamps with an explicit UTC offset.
- Calendar-only values use ISO 8601 dates.
- Authentication uses bearer JWTs at the gateway and service boundary.
- Tenant identity comes from authenticated claims, not a client-supplied tenant header or body property.
- Errors use RFC 9457-style `application/problem+json` responses.
- Collection endpoints use `page` and `pageSize` until a service explicitly adopts cursor pagination in a new API version.
- Commands that can be retried across a network should accept an `Idempotency-Key` header before production cutover.
- Services propagate `X-Correlation-ID` through synchronous calls and event envelopes.

## Compatibility Rules

The following changes are backward compatible within a major version:

- Add an optional request property.
- Add a response property that clients are allowed to ignore.
- Add an endpoint or HTTP response code.
- Relax a validation constraint.

The following changes require a new major version:

- Remove or rename a path, property, operation, or enum value.
- Make an optional request property required.
- Change a property's type or meaning.
- Tighten accepted value constraints.
- Change authentication or tenant semantics.

Deprecate the old contract before removal. Keep old and new routes operational during an agreed migration window.

## Event Contract Rules

- Event names use past tense because they describe facts, for example `booking.created`.
- The envelope carries `eventId`, `occurredAtUtc`, `correlationId`, `eventType`, and `schemaVersion`.
- Payload records use a `V<major>` suffix.
- Payloads contain primitives and contract-owned records only.
- Never publish domain entities, EF Core models, or internal domain events directly.
- Consumers must be idempotent by `eventId` because queues can deliver a message more than once.
- Additive optional fields are preferred; incompatible payload changes create a new schema version.

## Automated Checks

`Booknova.ContractTests` verifies that:

- every checked-in OpenAPI JSON document parses;
- required document metadata exists;
- public paths start with `/api/`;
- operation IDs are globally unique;
- operations declare tags and responses;
- representative event payloads keep their expected serialized shape.

These tests are intentionally dependency-light. A later platform phase can add semantic linting and consumer-driven contract tests when services run independently.
