# Database Schema Map

Status: **Phase 0 baseline** — ownership decided, tables not yet created.
Source: `MASTER_PRD.md` §28, `docs/architecture/architecture.md` §5.

---

## 1. Principles

1. **One PostgreSQL database**, one schema per module group.
2. **No cross-schema foreign keys.** Referential integrity across modules is an application
   concern, so a module can be extracted later without a data migration.
3. **A module's `DbContext` maps only its own schema** and may not query another schema.
4. **Money is `numeric(18,2)`** (or minor-unit `bigint` for zero-decimal currencies).
   Never `float`, `double` or `real`.
5. **Timestamps are `timestamptz`**, stored in UTC.
6. **Identifiers are `uuid`** generated application-side (`Guid.CreateVersion7()` for
   time-ordered keys) unless a natural key is genuinely stable.
7. **Financial and audit records are append-only.** Corrections are new rows, never updates.
8. **Soft delete only where the domain needs it** (e.g. catalogue items). Bookings, payments
   and ledger entries are never deleted.

---

## 2. Schema ownership

| Schema | Module(s) | Purpose |
| --- | --- | --- |
| `identity` | Identity | Accounts, roles, sessions |
| `customer` | Customers | Customer profiles, saved professionals |
| `provider` | Providers, Availability | Professional profiles, verification, skills, availability, slots |
| `catalog` | ServiceCatalog | Categories, services, packages, prices |
| `geo` | Geo | Addresses, localities, service areas (PostGIS) |
| `booking` | Bookings, Dispatch, Tracking, Quotations | Booking lifecycle, assignment, location events, quotes |
| `finance` | Payments, Payouts | Payments, attempts, refunds, ledger, earnings, payouts |
| `trust` | Reviews, Complaints | Reviews, responses, complaints, messages |
| `ops` | Notifications, Administration, Files | Notifications, settings, stored files |
| `audit` | Audit | Append-only audit log |

---

## 3. Tables by schema

### `identity`

| Table | Notes |
| --- | --- |
| `Users` | Email/phone normalized + unique; password hash; status; MFA fields |
| `UserRoles` | User ↔ role; roles are `Customer`, `Professional`, `Admin`, `Support` |
| `Sessions` | Server-side session representation; device, IP, last seen, revoked |
| `RefreshTokens` | Hashed token, rotation chain, reuse detection, expiry |

### `customer`

| Table | Notes |
| --- | --- |
| `CustomerProfiles` | 1:1 with `identity.Users`; display name, preferences |
| `SavedProfessionals` | Customer ↔ provider reference (no FK across schema) |

### `provider`

| Table | Notes |
| --- | --- |
| `ProviderProfiles` | Verification status, experience, languages, rating aggregate |
| `ProviderDocuments` | KYC references → `ops.StoredFiles`; private, never public |
| `ProviderSkills` | Provider ↔ `catalog.Services` |
| `ProviderServiceAreas` | Provider ↔ `geo.ServiceAreas` |
| `ProviderAvailability` | Working hours, breaks, days off |
| `Slots` | Computed/held availability windows |
| `BookingHolds` | Short-lived reservation to prevent double booking |

### `catalog`

| Table | Notes |
| --- | --- |
| `ServiceCategories` | Slug, name, ordering, active |
| `Services` | Category, slug, description, active |
| `ServicePackages` | Fixed-price offerings under a service |
| `ServicePrices` | Price rows with effective dates; `numeric(18,2)` |

### `geo`

| Table | Notes |
| --- | --- |
| `Localities` | Country → State → City → Locality → PostalCode |
| `Addresses` | Normalized internal address; `geography(Point,4326)` |
| `ServiceAreas` | `geography(Polygon,4326)` boundaries; GiST index |

### `booking`

| Table | Notes |
| --- | --- |
| `Bookings` | Status, schedule, totals snapshot, customer/provider refs |
| `BookingAssignments` | Assignment history; who, when, why |
| `BookingStatusHistory` | Append-only: previous/new status, actor, reason, metadata |
| `BookingLocationEvents` | Persisted checkpoints only (live coords live in Redis) |
| `DispatchAttempts` | Matching attempts, candidate set, outcome |
| `Offers` | Offer to a provider, expiry, response |
| `Quotes` | Quote header, validity, approval state |
| `QuoteItems` | Line items, labour/materials, `numeric(18,2)` |
| `ChangeOrders` | Post-approval scope changes |
| `JobEvidence` | Before/after media references → `ops.StoredFiles` |

### `finance`

| Table | Notes |
| --- | --- |
| `Payments` | Booking, gateway order id, amount, currency, status |
| `PaymentAttempts` | Every attempt; idempotency key unique |
| `Refunds` | Amount, reason, gateway reference, status |
| `LedgerEntries` | **Immutable.** Type, amount, currency, booking, external ref |
| `ProviderEarnings` | Accrued earnings per booking |
| `Payouts` | Settlement batches to providers |
| `Settlements` | Settlement ↔ ledger reconciliation |

### `trust`

| Table | Notes |
| --- | --- |
| `Reviews` | Booking, customer, provider, dimension scores, moderation status |
| `ReviewResponses` | One response per review, by the provider |
| `Complaints` | Ticket number, category, status, deadline, resolution |
| `ComplaintMessages` | Append-only thread; attachments → `ops.StoredFiles` |

### `ops`

| Table | Notes |
| --- | --- |
| `Notifications` | Channel, template, payload, delivery status |
| `NotificationTemplates` | Versioned templates per channel |
| `StoredFiles` | Blob reference, container, content type, size, owner, visibility |
| `SystemSettings` | Key/value operational settings |
| `OutboxMessages` | Transactional outbox for cross-process side effects |

### `audit`

| Table | Notes |
| --- | --- |
| `AuditLogs` | **Append-only.** Actor, action, target, timestamp, before/after, correlation id |

---

## 4. Indexing plan (initial)

| Area | Index |
| --- | --- |
| Identity | unique normalized email, unique normalized phone |
| Providers | status + category, availability lookups |
| Bookings | customer + status, provider + status, schedule range |
| Reviews | provider, booking (unique) |
| Payments | booking, external id (unique), status |
| Complaints | customer, booking, status |
| Geo | GiST on `Addresses.Location`, GiST on `ServiceAreas.Boundary` |
| Audit | timestamp, actor, target |

Add indexes from measurement, not speculation — but the ones above are required for
correctness or are certain to be hot.

---

## 5. Concurrency and integrity

- **Double booking:** PostgreSQL exclusion constraint on
  `(provider_id, tstzrange(start, end))` for active bookings, plus an application-level
  check. Both are required; neither alone is sufficient.
- **Idempotency:** unique index on `PaymentAttempts.IdempotencyKey` and on
  `LedgerEntries.ExternalReference` where present.
- **Optimistic concurrency:** `xmin`/row version on `Bookings` and `Payments`.
- **Append-only tables** (`BookingStatusHistory`, `LedgerEntries`, `AuditLogs`,
  `ComplaintMessages`) get no `UPDATE`/`DELETE` grants for the application role.

---

## 6. Migration policy

- Migrations are reviewed, reversible where practical, and **never applied automatically at
  startup** (PRD §22).
- One migration set per module `DbContext`.
- Destructive changes require an explicit expand → migrate → contract sequence.
- Production migrations run as a deliberate deployment step with a rollback plan.
