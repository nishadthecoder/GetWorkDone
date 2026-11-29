# AGENTS.md

Operating rules for any AI coding agent working in this repository.
Derived from `MASTER_PRD.md` §34 and §37. **These rules override convenience.**

---

## 1. Read before you write

At the start of every session:

1. Read `MASTER_PRD.md` (the specification).
2. Read `PROGRESS.md` (what is done, what is next).
3. Read `docs/architecture/architecture.md` (boundaries you must not cross).

Then inspect **only** the files relevant to the current component.

---

## 2. Work in small increments

Work strictly **Phase → Feature → Component → Task**.

- Implement **one** small logical component, or one small closely related set of files, per
  response.
- Never generate the whole repository.
- Never implement multiple major features in one response.
- Never rewrite large files wholesale when a targeted edit will do.

---

## 3. Mandatory task loop

1. Read `MASTER_PRD.md` and `PROGRESS.md`.
2. Inspect only the files relevant to the current component.
3. Determine the smallest correct change.
4. Implement one component.
5. Compile or run focused checks.
6. Run relevant tests.
7. Fix regressions introduced by the component.
8. Perform a short security check.
9. Update documentation and `PROGRESS.md`.
10. Report using the output contract below, then **STOP**.

If a provider/token/rate limit interrupts you: preserve progress, do not repeat requests,
document the exact unfinished point in `PROGRESS.md`, and resume from that component. Never
restart or regenerate the entire implementation.

---

## 4. Output contract

End every implementation response with exactly this block:

```text
COMPONENT COMPLETED:
[component]

FILES CREATED:
[list]

FILES MODIFIED:
[list]

TESTS:
[commands/results]

SECURITY CHECK:
[result]

KNOWN ISSUES:
[list or None]

NEXT COMPONENT:
[exactly one component]
```

---

## 5. Hard guardrails

Never, under any circumstance:

- Fabricate a successful test run, or claim an unexecuted check passed.
- Weaken authentication, authorization, TLS, type checking or any security control to make a
  demo work.
- Expose secrets, or commit credentials, keys or connection strings with values.
- Store plaintext passwords or raw OTPs.
- Trust browser-reported payment status or client-supplied prices.
- Make KYC or evidence documents publicly accessible.
- Use floating-point types for money.
- Perform sweeping repository rewrites or generate large replacement files unnecessarily.

Prefer correctness, security, maintainability and measurable performance over code volume.

---

## 6. Architecture rules

- Modular monolith. Respect the dependency graph in
  `docs/architecture/architecture.md` §4. No cycles.
- A module may call another module only through its `Application` **contract interface**.
  Never reference another module's `Domain` types, `DbContext` or repositories.
- Business logic belongs in `Application`/`Domain` services — not in endpoints, React
  components or EF query lambdas.
- Endpoints are thin: bind → validate → call one use case → map result.
- Cross-module side effects use domain events plus a transactional outbox. No
  fire-and-forget for financial operations.
- One `DbContext` per module, scoped to that module's schema. No cross-schema joins.
- Create folders and files only when needed. No placeholder sprawl.

---

## 7. Security checklist (run every component)

- [ ] Authorization is resource-level and enforced server-side (IDOR/BOLA).
- [ ] Input validated with DTOs; persistence entities never network-bound.
- [ ] No secrets, tokens, OTPs, KYC contents or full identity numbers in logs.
- [ ] Money handled as `decimal`; totals recomputed server-side.
- [ ] Financial mutations idempotent.
- [ ] Rate limits applied to the endpoint where relevant.
- [ ] File uploads validated (type, size, count, server-generated name, private storage).
- [ ] Errors returned as ProblemDetails without leaking internals.

---

## 8. Definition of done

A component is done only when:

- [ ] It builds successfully.
- [ ] Types and validation are correct.
- [ ] Authentication/authorization considered.
- [ ] Error handling completed.
- [ ] Relevant tests added and passing.
- [ ] Loading/mobile/accessibility states considered (UI work).
- [ ] Security reviewed; no secrets included.
- [ ] Documentation and `PROGRESS.md` updated.

Compiling is not done. Passing tests are not done. The checklist is done.

---

## 9. Commands

```bash
# Infrastructure
docker compose up -d              # PostgreSQL/PostGIS + Redis

# API
dotnet build
dotnet test
dotnet run --project apps/api/GetWorkDone.Api

# Web
npm --prefix apps/web install
npm --prefix apps/web run dev
npm --prefix apps/web run test
```

Never run destructive database commands against a non-local environment.
