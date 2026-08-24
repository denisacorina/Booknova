# ADR 0001: AWS Runtime and Primary Region

- Status: Accepted
- Date: 2026-08-08

## Context

Booknova needs low latency for Romanian users, EU data placement, independent service deployment, managed queues, and a migration path that a small team can operate.

The original plan assumed an AWS Bucharest Local Zone. AWS's current Region and Local Zone catalogs do not list a Bucharest or Romania location. Designing required infrastructure around that assumption would make the deployment impossible today.

References:

- [AWS Regions](https://docs.aws.amazon.com/global-infrastructure/latest/regions/aws-regions.html)
- [AWS Local Zones locations](https://aws.amazon.com/about-aws/global-infrastructure/localzones/locations/)

## Decision

- Use `eu-central-1` (Frankfurt) as the primary AWS Region and deploy production workloads across at least two Availability Zones.
- Treat “Romania-first” as a measurable latency, localization, and EU-residency requirement rather than a nonexistent placement target.
- Run stateless services on Amazon ECS with AWS Fargate during migration. This avoids operating Kubernetes while the service boundaries are still changing.
- Put public APIs behind Amazon API Gateway. Route private service traffic through VPC-integrated load balancing and service discovery.
- Use Amazon RDS for PostgreSQL. Every service owns a database and credentials; no service reads another service's tables.
- Use SNS topics with one SQS queue per consumer for integration events. This gives each consumer independent retries and dead-letter handling.
- Use ElastiCache for Redis only where measured caching or distributed coordination needs justify it.
- Use CloudWatch and AWS X-Ray-compatible OpenTelemetry instrumentation for logs, metrics, and traces.
- Re-evaluate Local Zone availability and measured latency before production launch and at least annually.

## Consequences

### Positive

- Every selected capability exists in the chosen Region.
- Fargate lowers platform operations work compared with EKS.
- Multi-AZ deployment gives a concrete availability baseline.
- SQS isolates slow or failing consumers and supports dead-letter queues.
- Service-owned database credentials enforce ownership more strongly than naming conventions alone.

### Negative

- Frankfurt is not Romanian in-country infrastructure.
- API Gateway, private networking, and one queue per consumer add cost and configuration.
- Fargate offers less scheduling control than EKS.
- Cross-region disaster recovery remains a separate design and cost decision.

## Rejected Alternatives

- Bucharest Local Zone: unavailable in the current AWS catalog.
- EKS during extraction: adds Kubernetes operations before Booknova needs that flexibility.
- One shared database schema: preserves tight coupling and prevents independent service ownership.
- Direct synchronous calls for all integration: creates runtime coupling and cascading failures.
