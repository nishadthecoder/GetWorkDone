# PROGRESS

Tracks Completed / Current / Next / Blocked so an AI session can resume without
re-reading or regenerating the repository (PRD §36).

**Last updated:** 2026-11-28

---

## Current phase

**Phase 0 — Requirements & Architecture** (PRD §35)

Goal: read the PRD, map dependencies and high-risk areas, finalize architecture, propose the
repository tree. **No broad code generation in this phase.**

---

## Completed

- [x] `MASTER_PRD.md` established as the single source of truth (converted from the `.docx`).
- [x] Toolchain verified: .NET SDK 10.0.403, Node 24.22.2, npm 11.19.1, Docker 29.9.2.
- [x] `docs/architecture/architecture.md` — style, layers, module catalogue, dependency
      graph, schema ownership, high-risk map, invariants, target tree.
- [x] `docs/decisions/001-modular-monolith.md` — ADR for the architectural style.
- [x] `docs/database/schema.md` — module → schema → table map.
- [x] `AGENTS.md` — operating rules for AI-assisted delivery.
- [x] `.env.example` — variable names only, no values.
- [x] `README.md` — project overview and how to navigate the docs.

---

## Current

Nothing in flight. Phase 0 deliverables are complete and awaiting review.

---

## Next

**Phase 1 — Foundation** (PRD §35). One component at a time, in this order:

1. `1.1` Repository scaffolding: `.gitignore`, `.editorconfig`, `Directory.Build.props`,
   `global.json` (pin SDK), `docker-compose.yml` (PostGIS + Redis only).
2. `1.2` .NET solution + five projects with the approved reference graph; empty but building.
3. `1.3` `GetWorkDone.Api` minimal host: configuration binding with startup validation,
   Serilog, ProblemDetails, `/health/live` + `/health/ready`, OpenAPI.
4. `1.4` `SharedKernel` primitives: `Entity`, `AggregateRoot`, `Money`, `Result`,
   `PagedResult`, `IClock`, `ICurrentUser`.
5. `1.5` EF Core baseline: `DbContext` conventions, schema-per-module mapping, migration
   tooling, no auto-migrate at startup.
6. `1.6` Next.js app shell: TypeScript strict, Tailwind, shadcn/ui init, lint/format.
7. `1.7` Test harness: xUnit + Testcontainers smoke test, Vitest, Playwright skeleton.
8. `1.8` CI: GitHub Actions — restore, format, build, test, container build.

Do **not** start Phase 2 (design system) or Phase 3 (identity) until Phase 1 is green.

---

## Blocked

- None.

---

## Decisions log

| Date | Decision | Record |
| --- | --- | --- |
| 2026-11-28 | Modular monolith, not microservices | `docs/decisions/001-modular-monolith.md` |
| 2026-11-28 | Schema-per-module, no cross-schema FKs | `docs/architecture/architecture.md` §5 |
| 2026-11-28 | Money as `numeric(18,2)` / `decimal` only | `docs/architecture/architecture.md` §5 |

## Open questions

See `docs/architecture/architecture.md` §9 — six open decisions to be resolved as ADRs
during Phase 1.
