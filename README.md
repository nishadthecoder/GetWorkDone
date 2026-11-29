# GetWorkDone

A three-sided home-services marketplace connecting customers with verified local service
professionals, while giving administrators full operational control. Web-first, launching in
Mumbai.

> **Status:** Phase 0 — architecture baseline. No application code yet.

---

## What this is

| | |
| --- | --- |
| **Product** | Get Work Done — home-services marketplace |
| **Market** | Mumbai, India (pilot) |
| **Sides** | Customers · Service professionals · Administrators |
| **Scope** | Discovery → booking → payment → live tracking → completion → reviews & complaints, plus professional onboarding and admin operations |

---

## Stack

| Layer | Technology |
| --- | --- |
| Web | Next.js, React, TypeScript, Tailwind CSS, shadcn/ui |
| API | C#, .NET 10, ASP.NET Core Minimal APIs |
| Data | EF Core + Npgsql, PostgreSQL + PostGIS |
| Cache / live state | Redis |
| Realtime | SignalR |
| Background jobs | Hangfire |
| Payments | Razorpay (behind `IPaymentGateway`) |
| Maps | Google Maps Platform |
| Files | Azure Blob Storage |
| Observability | Serilog, OpenTelemetry, Application Insights, Sentry |
| Tests | xUnit, Testcontainers, Playwright, Vitest |
| Infra | Docker, GitHub Actions, Azure Container Apps, Azure Key Vault, Cloudflare |

---

## Architecture in one paragraph

A **modular monolith**: one API, one web app, one PostgreSQL database, partitioned into
seventeen bounded modules with explicit contracts and an acyclic dependency graph. One
schema per module group, no cross-schema foreign keys, so any module can be extracted later
without a data migration. Business logic lives in `Application`/`Domain`; endpoints are thin.
See [`docs/architecture/architecture.md`](docs/architecture/architecture.md).

---

## Documentation

| Document | Purpose |
| --- | --- |
| [`MASTER_PRD.md`](MASTER_PRD.md) | The specification. Source of truth. |
| [`PROGRESS.md`](PROGRESS.md) | Completed / Current / Next / Blocked. Read this to resume. |
| [`AGENTS.md`](AGENTS.md) | Operating rules for AI-assisted delivery. |
| [`docs/architecture/architecture.md`](docs/architecture/architecture.md) | Layers, modules, dependency graph, invariants. |
| [`docs/database/schema.md`](docs/database/schema.md) | Schema ownership, tables, indexing, concurrency. |
| [`docs/decisions/`](docs/decisions/) | Architecture decision records. |
| [`.env.example`](.env.example) | Environment variable names (no values). |

---

## Repository layout

```text
apps/web/          Next.js application
apps/api/          .NET solution (Api, Application, Domain, Infrastructure, Contracts)
tests/             Unit, integration, e2e
infrastructure/    Docker and deployment assets
docs/              Architecture, database, api, security, decisions
```

---

## Getting started

> Not yet runnable — Phase 1 creates the solution, the web app and the local infrastructure.

Planned local workflow:

```bash
docker compose up -d                                  # PostgreSQL/PostGIS + Redis
dotnet run --project apps/api/GetWorkDone.Api         # API
npm --prefix apps/web run dev                         # Web
```

---

## Non-negotiables

1. The backend owns every state transition; the client never sends a status.
2. Prices and totals are recomputed server-side.
3. Payment success is proven by a verified webhook, never a redirect.
4. All financial mutations are idempotent.
5. Money is `decimal`/`numeric` — never floating point.
6. OTPs and passwords are stored only as hashes.
7. KYC and evidence files are private, served via short-lived signed URLs.
8. Authorization is resource-level and enforced server-side.
9. No secrets in the repository.
10. Every administrative action is audited.

---

## License

Proprietary. All rights reserved.