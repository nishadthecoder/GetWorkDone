# Architecture

Status: **Phase 0 baseline** — approved direction, no code yet.
Source of truth: [`MASTER_PRD.md`](../../MASTER_PRD.md) §4, §28, §35.

---

## 1. Architectural style

**Modular monolith.** One deployable API process, one deployable web app, one PostgreSQL
database. Modules are logical bounded contexts with explicit public contracts and a
one-directional dependency graph.

Explicitly rejected for now: microservices, separate databases per module, message broker,
event sourcing, CQRS frameworks. These are introduced only if measurement justifies them
(PRD §1 "Maintainability").

Consequences we accept:

- Module boundaries are enforced by **code review, project references and architecture
  tests**, not by the network. A violation is a build/test failure, not a runtime 404.
- Cross-module calls are in-process method calls against interfaces. They are cheap, so
  discipline must come from the dependency rules in §4.
- A module can later be extracted into a service because it already owns its schema and
  talks through contracts.

---

## 2. Solution layers

| Project | Responsibility | May reference |
| --- | --- | --- |
| `GetWorkDone.Domain` | Entities, aggregates, value objects, domain events, invariants, state machines. No I/O, no EF Core attributes beyond mapping needs. | nothing |
| `GetWorkDone.Application` | Use cases, module public contracts (interfaces), DTOs, validation, ports for external services. | `Domain` |
| `GetWorkDone.Infrastructure` | EF Core `DbContext`s, migrations, Redis, Razorpay, Google Maps, Blob Storage, SignalR hubs, Hangfire jobs, email/SMS adapters. | `Application`, `Domain` |
| `GetWorkDone.Api` | Minimal API endpoint groups, auth/authz wiring, middleware pipeline, rate limiting, ProblemDetails, OpenAPI, health checks, composition root. | `Application`, `Infrastructure` |
| `GetWorkDone.Contracts` | Transport DTOs shared with the Next.js client. No logic, no dependencies. | nothing |

Dependency direction is strictly downward. `Domain` never references `Application`;
`Application` never references `Infrastructure`; `Api` is the only composition root.

**Business logic lives in `Application`/`Domain`.** Endpoints are thin: bind → validate →
call one use case → map result. No business rules in endpoints, React components or EF
query lambdas.

---

## 3. Module catalogue

Seventeen modules, matching PRD §4. Each module owns its aggregates, its schema, its
public contract interface and its endpoints.

| # | Module | Owns | Key aggregates |
| --- | --- | --- | --- |
| 0 | `SharedKernel` | Primitives only | `Entity`, `AggregateRoot`, `Money`, `Result`, `DomainEvent`, `IClock`, `ICurrentUser`, `PagedResult` |
| 1 | `Identity` | Accounts, roles, sessions | `User`, `UserRole`, `Session`, `RefreshToken` |
| 2 | `Customers` | Customer profile | `CustomerProfile`, `SavedProfessional` |
| 3 | `Providers` | Professional profile, verification, skills, availability | `ProviderProfile`, `ProviderDocument`, `ProviderSkill`, `ProviderAvailability` |
| 4 | `ServiceCatalog` | Categories, services, packages, prices | `ServiceCategory`, `Service`, `ServicePackage`, `ServicePrice` |
| 5 | `Geo` | Addresses, service areas, spatial queries | `Address`, `ServiceArea`, `Locality` |
| 6 | `Availability` | Slot computation, conflict prevention | `Slot`, `BookingHold` |
| 7 | `Bookings` | Booking lifecycle + state machine | `Booking`, `BookingAssignment`, `BookingStatusHistory` |
| 8 | `Dispatch` | Provider matching and assignment | `DispatchAttempt`, `Offer` |
| 9 | `Tracking` | Live location pipeline | `BookingLocationEvent` |
| 10 | `Quotations` | Quotes, change orders, evidence | `Quote`, `QuoteItem`, `ChangeOrder`, `JobEvidence` |
| 11 | `Payments` | Gateway, orders, webhooks, ledger | `Payment`, `PaymentAttempt`, `Refund`, `LedgerEntry` |
| 12 | `Payouts` | Provider earnings and settlement | `ProviderEarning`, `Payout`, `Settlement` |
| 13 | `Reviews` | Ratings and responses | `Review`, `ReviewResponse` |
| 14 | `Complaints` | Support tickets and disputes | `Complaint`, `ComplaintMessage` |
| 15 | `Notifications` | Multi-channel delivery | `Notification`, `NotificationTemplate` |
| 16 | `Administration` | Ops console facade, moderation, settings | read models + commands over other modules |
| 17 | `Files` | Blob storage, signed URLs, upload validation | `StoredFile` |
| 18 | `Audit` | Append-only audit trail | `AuditLog` |

`Administration` is deliberately a **facade**: it composes other modules' public contracts
and never reaches into their internals or `DbContext`s.

---

## 4. Dependency rules (must stay acyclic)

```mermaid
graph TD
  SK[SharedKernel]
  ID[Identity]
  FI[Files]
  AU[Audit]
  NO[Notifications]
  GE[Geo]
  SC[ServiceCatalog]
  CU[Customers]
  PR[Providers]
  AV[Availability]
  BK[Bookings]
  DI[Dispatch]
  TR[Tracking]
  QU[Quotations]
  PA[Payments]
  PO[Payouts]
  RE[Reviews]
  CO[Complaints]
  AD[Administration]

  ID --> SK
  FI --> SK
  AU --> SK
  NO --> SK
  GE --> SK
  SC --> SK
  CU --> ID
  CU --> FI
  CU --> GE
  PR --> ID
  PR --> FI
  PR --> GE
  PR --> SC
  AV --> PR
  AV --> SC
  BK --> CU
  BK --> PR
  BK --> SC
  BK --> AV
  BK --> GE
  DI --> BK
  DI --> PR
  DI --> AV
  DI --> GE
  TR --> BK
  TR --> PR
  QU --> BK
  QU --> PR
  QU --> FI
  PA --> BK
  PA --> CU
  PA --> PR
  PO --> PA
  PO --> PR
  RE --> BK
  RE --> CU
  RE --> PR
  CO --> BK
  CO --> CU
  CO --> PR
  CO --> FI
  CO --> PA
  AD --> BK
  AD --> PR
  AD --> PA
  AD --> CO
  AD --> RE
  AD --> SC
  AD --> AU
```

Rules:

1. **No cycles.** Enforced by an architecture test that reflects over module references.
2. **No skipping layers.** A module may only call another module's `Application` contract
   interface — never its `Domain` types, `DbContext` or repositories.
3. **No shared mutable state.** Modules exchange IDs and DTOs, not entity instances.
4. **`SharedKernel` stays tiny.** If a type is only used by two modules, it belongs in one
   of them, not in the kernel.
5. **`Administration` is read-mostly.** It issues commands through the owning module's
   contract; it never mutates another module's tables directly.

### Cross-module communication

- **Synchronous:** interface call in-process, returning `Result<T>`.
- **Asynchronous / side effects:** domain events dispatched in-process after commit, with a
  transactional **outbox** for anything that leaves the process (email, SMS, webhooks,
  Hangfire enqueue). Never fire-and-forget for financial operations (PRD §23).
- **Reads across modules:** each module exposes query contracts returning its own DTOs.
  No cross-module joins in EF queries; compose in `Application`.

---

## 5. Database ownership

One PostgreSQL database, **one schema per module group**. A module's `DbContext` maps only
its own schema and may not query another schema.

| Schema | Modules |
| --- | --- |
| `identity` | Identity |
| `customer` | Customers |
| `provider` | Providers, Availability |
| `catalog` | ServiceCatalog |
| `geo` | Geo (PostGIS) |
| `booking` | Bookings, Dispatch, Tracking, Quotations |
| `finance` | Payments, Payouts |
| `trust` | Reviews, Complaints |
| `ops` | Notifications, Administration, Files |
| `audit` | Audit |

Cross-schema foreign keys are **not** used. Referential integrity across modules is
enforced by application rules plus periodic consistency jobs, so a module can be extracted
later without a data migration.

Money columns are `numeric(18,2)` (or minor-unit `bigint` where a currency has no
decimals). **Never** `float`/`double`/`real` (PRD §16).

---

## 6. High-risk areas (Phase 0 mapping)

These get extra design attention, extra tests and explicit review before merge.

| Risk | Why it matters | Mitigation |
| --- | --- | --- |
| **Booking state machine** | Illegal transitions corrupt money and trust | Single transition table in `Domain`; every transition writes `BookingStatusHistory`; no status field writable from API |
| **Payment truth** | Browser redirects are forgeable | Webhook signature verification + idempotency keys + immutable ledger; browser return is advisory only |
| **Double booking** | Two customers, one slot | DB exclusion constraint on provider+time range **and** application check; concurrency tests |
| **IDOR / BOLA** | Cross-tenant data leak | Resource-level ownership checks in every query; negative tests per module |
| **OTP handling** | Replay and brute force | Hashed verifier, expiry, attempt cap, single-use, throttles |
| **KYC / evidence privacy** | Legal exposure | Private container, short-lived signed URLs, no public URLs, no logging of contents |
| **Live location** | Stalking / privacy | Tracking only during authorized travel window; SignalR subscription ownership check; Redis-only retention |
| **Money arithmetic** | Rounding drift | `decimal` end-to-end, server recomputes totals, no client-supplied amounts |
| **Rate limiting** | Abuse and cost | Endpoint-specific policies, Redis-backed distributed counters |
| **Migration safety** | Production outage | No auto-migrate at startup; reviewed, reversible migrations |

---

## 7. Non-negotiable invariants

1. The backend owns every state transition. The client never sends a status.
2. Prices and totals are recomputed server-side from authoritative data.
3. Payment success is proven by a verified webhook, never by a redirect or client callback.
4. All financial mutations are idempotent.
5. Money is `decimal`/`numeric`. No floating point, ever.
6. OTPs and passwords are stored only as hashes.
7. KYC and evidence files are private; access is via short-lived signed URLs.
8. Authorization is resource-level and enforced server-side. Hidden UI is not security.
9. No secrets in the repository. `.env.example` holds names only.
10. Every administrative action is audited with actor, action, target, timestamp, before/after.

---

## 8. Proposed repository tree (final target)

The workspace root **is** the repository root.

```text
GetWorkDone/
├── apps/
│   ├── web/                          # Next.js + TypeScript
│   │   ├── app/                      # App Router routes, layouts, server components
│   │   ├── components/               # shared UI (design system)
│   │   ├── features/                 # feature-sliced client code
│   │   ├── hooks/
│   │   ├── lib/                      # api client, formatters, guards
│   │   ├── services/                 # typed calls into GetWorkDone.Contracts
│   │   ├── types/
│   │   ├── styles/
│   │   └── tests/
│   └── api/
│       ├── GetWorkDone.Api/
│       ├── GetWorkDone.Application/
│       ├── GetWorkDone.Domain/
│       ├── GetWorkDone.Infrastructure/
│       └── GetWorkDone.Contracts/
├── tests/
│   ├── GetWorkDone.UnitTests/
│   ├── GetWorkDone.IntegrationTests/
│   └── e2e/                          # Playwright
├── infrastructure/
│   ├── docker/
│   └── deployment/
├── docs/
│   ├── architecture/                 # this file
│   ├── api/
│   ├── database/
│   ├── security/
│   ├── development/
│   ├── deployment/
│   └── decisions/                    # ADRs
├── scripts/
├── docker-compose.yml
├── MASTER_PRD.md
├── AGENTS.md
├── PROGRESS.md
├── README.md
└── .env.example
```

Inside `Application`/`Domain`/`Infrastructure`, code is grouped by module:

```text
GetWorkDone.Application/
├── Common/                           # Result, PagedResult, validation, behaviours
└── Modules/
    ├── Identity/
    │   ├── Contracts/                # public interfaces + DTOs other modules may use
    │   ├── UseCases/
    │   └── ...
    ├── Bookings/
    └── ...
```

**Create folders and files only when needed.** No placeholder sprawl (PRD §4.1).

---

## 9. Open decisions (to be recorded as ADRs when resolved)

| # | Question | Leaning |
| --- | --- | --- |
| 1 | Cookie sessions vs. bearer + refresh for the web client | Cookie-first (PRD §21.2) |
| 2 | Single `DbContext` per module vs. per schema group | Per module, schema-scoped |
| 3 | Outbox implementation (custom table vs. library) | Custom table + Hangfire dispatcher |
| 4 | Feature flag storage (config vs. DB) | Config-backed initially (PRD §31) |
| 5 | Monorepo tooling (npm workspaces vs. pnpm) | Decide in Phase 1 |
| 6 | OpenAPI generation strategy (build-time vs. runtime) | Build-time artifact |
