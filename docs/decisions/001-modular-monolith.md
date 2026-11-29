# ADR 001 — Modular monolith over microservices

- **Status:** Accepted
- **Date:** 2026-11-28
- **Phase:** 0

## Decision

Build Get Work Done as a **modular monolith**: a single ASP.NET Core API deployment, a
single Next.js web deployment and a single PostgreSQL database, internally partitioned into
seventeen bounded modules with explicit contracts and an acyclic dependency graph.

## Context

The product is a three-sided marketplace (customers, professionals, administrators) with
strong transactional requirements around bookings, payments and a financial ledger. It is
pre-revenue, launching in one city (Mumbai), with a small team and an AI-assisted delivery
process that must produce small, verifiable increments.

The domains that would be split in a microservice design — bookings, dispatch, payments,
payouts — are exactly the ones with the tightest consistency requirements. Splitting them
would force distributed transactions or sagas before the business rules are even stable.

## Alternatives considered

1. **Microservices from day one.** Rejected: distributed transactions across booking and
   payment, network failure modes, per-service CI/CD and observability overhead, and
   premature boundary decisions made before the domain is understood.
2. **Single-layer monolith (no module boundaries).** Rejected: the PRD's security and
   auditability requirements demand clear ownership of data and authorization per context;
   an unstructured monolith makes IDOR prevention and later extraction much harder.
3. **Modular monolith (chosen).** Keeps in-process transactions and simple deployment while
   enforcing boundaries that make future extraction mechanical rather than archaeological.

## Reason

- Booking → payment → ledger flows need ACID transactions today.
- One database with schema-per-module gives ownership without distributed consistency.
- Module contracts are ordinary interfaces, so extraction later is a refactor, not a rewrite.
- Operational surface stays small: one API, one web app, one database, one Redis.
- Matches the PRD's stated principle: introduce distributed complexity only when
  measurements justify it.

## Consequences

**Positive**

- Simple local development (`docker compose up` + `dotnet run` + `npm run dev`).
- Real transactions for money and booking state.
- Fast refactoring while the domain model is still settling.
- One place to enforce cross-cutting security (auth, rate limits, headers, audit).

**Negative / accepted costs**

- Boundaries are enforced by discipline, project references and architecture tests rather
  than by the network. A careless `using` can violate them; CI must catch it.
- A single process means one blast radius for a memory leak or a runaway query.
- Scaling is coarse-grained: we scale the whole API, not one hot module.
- Schema-per-module requires us to avoid cross-schema foreign keys, so referential
  integrity across modules is an application concern.

**Guardrails**

- Architecture test fails the build on any module reference not in the approved graph.
- No module may reference another module's `Domain` or `DbContext`.
- Cross-module side effects go through domain events plus a transactional outbox.
- Revisit this ADR if any single module's load profile diverges by an order of magnitude
  from the rest, or if a module's team ownership becomes genuinely independent.
