# GET WORK DONE

## Master Product Requirements Document

*Secure, scalable home-services marketplace • Web-first modular monolith • Mumbai pilot*

| Product | Get Work Done |
| --- | --- |
| Initial market | Mumbai, India |
| Primary stack | Next.js + TypeScript + ASP.NET Core 10 + PostgreSQL/PostGIS + Redis |
| Document purpose | Master specification for AI-assisted incremental implementation |

**Version 1.0 • 28 November 2026**

# Executive Summary

Get Work Done is a three-sided home-services marketplace connecting customers with verified local service professionals while giving administrators complete operational control. The product supports ordinary repairs, scheduled services, quote-based work, payments, real-time service tracking, reviews, complaints and professional onboarding from a single web application.

- Customers: discover, schedule, pay, track, review and raise complaints.

- Service professionals: onboard, define skills and service areas, receive jobs, manage schedules, submit quotations and view earnings.

- Administrators: verify professionals, configure services and pricing, manage jobs, resolve disputes, process refunds and monitor financial/audit events.

# 1. Product Goals and Principles

- Trust: verification, transparent pricing, auditable workflows, reviews and dispute handling.

- Speed: fast service discovery, scheduling, provider matching and low-latency interfaces.

- Local relevance: city/locality/postal-code service areas and PostGIS-backed proximity matching.

- Security and privacy by default: least privilege, secure sessions, protected KYC, limited live tracking and robust auditing.

- Maintainability: modular monolith first; introduce distributed complexity only when measurements justify it.

- AI-assisted delivery discipline: implement in small, testable components to avoid rate/token limits and reduce regressions.

# 2. Application Experiences

## 2.1 Public and Customer Experience

- Home, Services, Service Category, Service Detail and Professional Profile

- Become a Professional, How It Works, About, Contact, Safety, FAQ, Terms, Privacy and Cancellation Policy

- Customer dashboard: overview, upcoming/active/history bookings, saved professionals and addresses, payments, invoices, reviews, complaints, notifications, profile and security

## 2.2 Professional Portal

- Multi-step application and verification

- Skills, service areas and availability

- Online/offline status and eligible job offers

- Accept/reject job requests; travel and job-stage status

- Quotation/change-order flow; before/after evidence

- Schedule/calendar, earnings, payout history and factual performance metrics

## 2.3 Administration Portal

- Bookings and assignment operations

- Customers, professionals and applications

- Services, categories, pricing and service areas

- Payments, payouts, refunds and complaints

- Review moderation, promotions, notifications and reports

- Audit logs and system settings

# 3. Required Technology Stack

| Layer | Technology |
| --- | --- |
| Web frontend | Next.js, React, TypeScript |
| UI | Tailwind CSS, shadcn/ui |
| State/forms | TanStack Query, React Hook Form, Zod; Zustand only where justified |
| Backend | C#, .NET 10, ASP.NET Core Minimal APIs |
| Data access | Entity Framework Core + Npgsql |
| Database | PostgreSQL + PostGIS |
| Cache/live state | Redis |
| Realtime | SignalR |
| Background jobs | Hangfire |
| Authentication | ASP.NET Core Identity; secure cookie-based web sessions preferred |
| Payments | Razorpay via IPaymentGateway abstraction |
| Maps | Google Maps Platform: Places, Geocoding, Routes, Dynamic Maps |
| Files | Azure Blob Storage |
| Logging/telemetry | Serilog, OpenTelemetry, Application Insights, Sentry |
| Testing | xUnit, Testcontainers, Playwright, Vitest |
| Infrastructure | Docker, GitHub Actions, Azure Container Apps, Azure Key Vault, Cloudflare |

# 4. Architecture

Use a modular monolith. Do not start with microservices. Each bounded module must expose explicit contracts and avoid circular dependencies. Business logic belongs in application/domain services, not UI components or thin endpoints.

```text
Identity | Customers | Providers | ServiceCatalog | Availability
Bookings | Dispatch | Tracking | Quotations | Payments | Payouts
Reviews | Complaints | Notifications | Administration | Files | Audit
```

## 4.1 Repository Structure

```text
get-work-done/
  apps/
    web/
      app/ components/ features/ hooks/ lib/ services/ types/ styles/ tests/
    api/
      GetWorkDone.Api/
      GetWorkDone.Application/
      GetWorkDone.Domain/
      GetWorkDone.Infrastructure/
      GetWorkDone.Contracts/
  tests/
    GetWorkDone.UnitTests/
    GetWorkDone.IntegrationTests/
    e2e/
  infrastructure/
    docker/ deployment/
  docs/
    architecture/ api/ database/ security/ decisions/
  scripts/
  docker-compose.yml
  MASTER_PRD.md
  AGENTS.md
  PROGRESS.md
  README.md
  .env.example
```

Create folders and files only when needed. Do not generate hundreds of empty placeholders.

# 5. User Roles and Authorization

## 5.1 Customer

- Manage account/profile and saved addresses

- Browse/search/filter services and professionals

- Book, schedule, reschedule and pay

- Track assigned professional during eligible booking stages

- View invoices, submit reviews, complaints and refund requests

## 5.2 Service Professional

- Apply, submit verification information and bank/payout details

- Configure skills, service categories, service area and availability

- Receive eligible jobs and accept/reject per business rules

- Navigate, update job status, quote additional work and upload evidence

- View earnings, settlements and factual service metrics

## 5.3 Administrator

- Manage users, services, categories, pricing and service zones

- Review/approve/reject/suspend professionals

- Manage bookings/reassignments, disputes, refunds and reviews

- Access financial reports and audit records under least-privilege policies

Use policy-based and resource-level authorization. Hidden frontend controls are never a security boundary.

# 6. Public Website and SEO

- Server-render/index public service and locality pages.

- Support routes such as /mumbai/plumber and /mumbai/borivali/plumber without hardcoding Mumbai into business logic.

- Metadata, canonical URLs, sitemap.xml, robots.txt, semantic HTML, accessible headings, internal linking and appropriate structured data.

- Avoid thin, duplicate programmatic SEO pages. Each indexed page must provide useful, locality-specific information.

# 7. Service Catalogue and Browse

- Launch categories: Plumbing, Electrical, Carpentry, Appliance Repair. Later: Painting, Cleaning, AC repair, Pest Control, Masonry, Tiling, Renovation.

- Database-driven categories and packages; never hardcode catalogue values in frontend components.

- Search by service/category/location; server-side filters for availability, approximate price, rating, locality and type.

- Sort by recommended, rating, price and availability. Paginate all substantial lists.

# 8. Professional Profiles and Onboarding

- Public profile: display name/photo, verification status, experience, skills, languages, approximate service area, jobs completed, ratings/reviews, starting price and warranty information.

- Never expose home address, identity-document numbers, bank details or unnecessary private information.

Onboarding sequence:

1. Account

2. Personal information

3. Profile photograph

4. Service category

5. Skills

6. Experience

7. Service areas

8. Availability

9. Verification documents

10. Bank/payout information

11. Terms and consent

12. Submit application

Application statuses: Draft, Submitted, UnderReview, NeedsInformation, Approved, Rejected, Suspended. KYC and sensitive documents must remain in private object storage and use expiring signed URLs when supported.

# 9. Booking Lifecycle

```text
Select Service -> Configure -> Address -> Date/Time -> Estimate
-> Checkout -> Payment -> Confirmation -> Provider Assignment
-> Tracking -> Service -> Completion -> Review
```

## 9.1 Booking State Machine

The backend owns all transitions. Never accept arbitrary status changes from the browser.

```text
Draft -> AwaitingPayment -> Confirmed -> SearchingProvider -> Assigned
-> ProviderEnRoute -> Arrived -> InProgress -> AwaitingCustomerApproval
-> Completed -> Settled

Alternate outcomes:
CancelledByCustomer | CancelledByProvider | CancelledByAdmin
NoProviderAvailable | Disputed | RefundPending | Refunded
```

Every transition records booking ID, previous/new status, timestamp, actor, reason and relevant metadata.

# 10. Scheduling Engine

- Consider working hours, breaks, days off, existing bookings, service duration, travel time, service area and emergency availability.

- Prevent double bookings with both application validation and appropriate database constraints/concurrency controls.

- Calculate trusted availability server-side.

# 11. Provider Matching

Eligibility: correct skill, approved/active status, accepting work, compatible service area, available slot and no schedule conflict. Ranking may use distance, ETA, relevant completed work, customer rating and reliability signals. Keep the algorithm configurable, auditable and free of protected/discriminatory attributes.

# 12. Geospatial and Maps

Use PostGIS for internal proximity/service-area queries such as providers within N kilometres and whether a point falls within a service boundary. Use Google Maps Platform for address autocomplete, geocoding, customer pin selection, dynamic maps, routes and ETA. Store normalized internal addresses; never use a formatted external address as a primary key.

# 13. Live Provider Tracking

```text
Professional PWA/browser -> ASP.NET Core tracking endpoint -> Redis latest location
-> SignalR -> authorized customer tracking screen
```

- Enable tracking only after the professional starts travel for an authorized active booking.

- Accept location updates at an operationally sensible interval such as roughly 10-15 seconds during travel; tune after measurement.

- Keep recent/current coordinates in Redis; persist only meaningful events/checkpoints required for operations/audit.

- Stop tracking after arrival/completion or when the booking state no longer permits it.

- SignalR subscriptions must verify the requesting customer owns the booking or has an explicit authorized role.

# 14. Job Verification OTPs

- Distinct verification for Start Job, Approve Change Order and Complete Job.

- Never store plain OTP values; store a secure verifier/hash.

- Set expiration, maximum attempts and generation/verification throttles.

- Invalidate on successful use and prevent replay.

# 15. Quotations and Renovation Workflow

Support both fixed-price services and quote-based work. Quotes include items, labour, materials, taxes, discount, validity, customer approval/rejection, revisions and change orders.

Larger renovation workflow: inspection -> quotation -> customer approval -> deposit -> milestones -> progress/evidence -> change orders -> milestone payments -> final inspection -> completion -> warranty. Keep renovation behind a feature flag if excluded from MVP.

# 16. Checkout and Financial Integrity

- Show service, provider when assigned, address, schedule, base amount, fees, discount, tax and total.

- Never trust frontend-calculated prices. Backend recomputes totals from authoritative data.

- Never use floating-point types for money; use decimal/numeric fixed precision.

# 17. Payments and Marketplace Ledger

Integrate Razorpay behind an IPaymentGateway interface. Backend creates orders, verifies payment signatures and processes authenticated webhooks. Browser redirects/success messages are never proof of payment. Webhooks and financial mutations require idempotency.

- Financial records: Payment, PaymentAttempt, Refund, Commission, ProviderEarning, Settlement, LedgerEntry.

- Transaction types may include CustomerPayment, PlatformCommission, ProfessionalEarning, Tax, Tip, Refund, Adjustment, Settlement and SettlementReversal.

- Ledger entries include unique ID, booking, amount, currency, type, timestamp and external reference when applicable. Prefer immutable financial records.

- Marketplace split settlement can be enabled only after payment-provider eligibility and compliance are confirmed; keep MVP independent of that approval.

# 18. Reviews

- Only eligible completed bookings can create a review.

- Dimensions: overall, quality, punctuality, behaviour, value, written review and optional photographs.

- Prevent duplicates/unauthorized reviews; professional may submit one response; maintain moderation status.

# 19. Complaints and Support

- Complaint: ticket number, booking, category, description, attachments, requested resolution, parties, assigned support staff, status, dates/deadline, resolution and refund association.

- Statuses: Open, UnderReview, AwaitingCustomer, AwaitingProvider, Escalated, Resolved, Closed.

- Maintain immutable/append-oriented history for material complaint actions.

# 20. Notifications

Use INotificationService with in-app, email, SMS and Web Push channels. Process non-interactive delivery asynchronously. Events include booking confirmation, assignment, travelling/arrival, work start, quote/change order, payment, completion, complaint, refund and payout updates.

# 21. Security Requirements

## 21.1 Rate Limiting

Use endpoint-specific ASP.NET Core limiting. Values are configurable starting points and require production tuning.

| Endpoint/operation | Initial policy |
| --- | --- |
| Anonymous reads | ~60 requests/IP/minute |
| Authenticated API | ~120 requests/user/minute |
| Search | ~30 requests/user/minute |
| Login | ~5 attempts/IP/min plus account protections |
| Registration | ~5 attempts/IP/hour where appropriate |
| OTP generation | 3/phone/15 minutes |
| OTP verification | 5 attempts/OTP/session |
| Password reset | 3/account/hour |
| Booking creation | ~10/user/10 minutes |
| Location update | ~1 accepted update/10-15 sec while active |
| Payment/refund | Strict order/user limits + idempotency |
| Complaint submission | Strict per-user limits |

Use Redis/distributed state where multiple instances must share enforcement. Return HTTP 429 and Retry-After where practical.

## 21.2 Authentication and Sessions

- Prefer Secure + HttpOnly cookies for web authentication with appropriate SameSite configuration.

- Support reasonable session expiry, session listing/revocation and logout-all-devices.

- If refresh tokens are used, rotate them, store secure server-side representations and detect reuse where practical.

- Avoid localStorage for sensitive authentication tokens when a safer cookie architecture is available.

- Admins should support stronger authentication such as MFA before production access to sensitive controls.

## 21.3 Authorization / IDOR Protection

- Customer reads only owned bookings/addresses/payments.

- Professional accesses only eligible/assigned jobs and their own payout records.

- Support/admin access to KYC, bank information and complaint evidence must be explicit and least privilege.

- Apply resource-level ownership checks to API and SignalR connections.

## 21.4 OWASP-Oriented Application Security

- Protect against SQL injection, XSS, CSRF, SSRF, IDOR/BOLA, mass assignment, broken authorization, brute force/credential stuffing, path traversal, open redirects, malicious uploads and sensitive-data leakage.

- Use DTOs and validation; never network-bind persistence entities directly.

- Cookie-authenticated state-changing endpoints must use suitable CSRF protection.

- Production CORS must whitelist official origins. Never use unrestricted CORS.

## 21.5 Security Headers

- Content-Security-Policy with frame-ancestors

- X-Content-Type-Options

- Referrer-Policy

- Permissions-Policy

- HSTS in production

## 21.6 Secrets

- Never commit database passwords, payment secrets, map secrets, storage credentials, signing keys, email/SMS credentials.

- Local: environment variables/user secrets. Production: Azure Key Vault and managed identity where appropriate.

- .env.example contains variable names only.

## 21.7 File Upload Security

- Validate authorization, MIME/content type, extension, magic bytes where feasible, maximum size/count and target storage.

- Generate server-side names; never trust filenames from browsers.

- Keep KYC/evidence private, guard signed URLs, prevent executable files from trusted origins and allow malware scanning architecture.

- Strip unnecessary image metadata where appropriate.

## 21.8 Privacy, Logging and Audit

- Protect phone/email, home addresses, KYC, bank details, location and complaint evidence. Collect only necessary data.

- Never log passwords, OTPs, tokens, payment credentials, secrets, full identity numbers or KYC contents.

- Structured logs use correlation IDs. Log security-relevant events and financial state changes.

- Audit administrative actions with actor, action, target, timestamp, relevant before/after metadata and correlation ID.

# 22. Performance and Optimization

- Index deliberately: normalized email/phone; provider status/category/availability; bookings by customer/provider/status/schedule; reviews by provider/booking; payments by booking/external ID/status; complaints by customer/booking/status; spatial indexes for PostGIS.

- Avoid EF Core N+1 patterns; use projections and AsNoTracking for read-only queries where appropriate.

- Paginate all unbounded lists and enforce maximum page size; cursor pagination for large time-ordered datasets.

- Redis-cache appropriate reference/catalog data with TTL and invalidation. Never casually cache sensitive authorization or payment decisions.

- Use Next.js server components where useful, lazy loading, code splitting, image optimization, compression, CDN delivery, small bundles and load map/tracking libraries only on pages that need them.

- Use database connection pooling and safe migration processes; do not execute risky production migrations automatically at startup.

## 22.1 Initial Performance Targets

| Metric | Engineering target |
| --- | --- |
| Cached API | <200 ms server response where realistic |
| Normal DB-backed API | <500 ms where realistic |
| LCP | <2.5 s at p75 on important public pages where conditions permit |
| INP | <200 ms |
| CLS | <0.1 |

Measure production percentiles before optimizing. Do not remove useful functionality merely to manipulate scores.

# 23. Background Jobs and Resilience

- Use Hangfire for email/notifications, reminders, invoice generation, scheduled cleanup and payout reconciliation.

- Jobs must be idempotent, retry-safe, observable and failure-reporting.

- External-service calls require timeouts, CancellationTokens, bounded retries/exponential backoff where safe and circuit breakers where appropriate.

- Never blindly retry payment creation; use idempotency. Do not use untracked fire-and-forget tasks for critical financial operations.

# 24. API Design, Idempotency and Concurrency

- /api/v1/auth, /services, /providers, /bookings, /payments, /reviews, /complaints, /admin.

- Use appropriate HTTP codes and standardized ProblemDetails errors. Generate OpenAPI contracts.

- Idempotency required where duplicate submission could create material harm: booking/payment/order creation, refunds, quotation acceptance and sensitive completion actions.

- Mitigate races for slots, simultaneous accepts, payment-webhook/browser-return races, duplicate pay clicks and duplicate webhooks using transactions, unique constraints and concurrency controls.

# 25. UX and Accessibility

- Mobile-first responsive interface at ~360, 390, 768, 1024 and 1440 px.

- Clear loading/skeleton/empty/error/success states; prevent double submission and show mutation progress.

- Target WCAG 2.2 AA where practical: semantic HTML, labels, keyboard navigation, visible focus, suitable contrast and accessible dialogs.

- Professional experience should be PWA-capable with installability, web push and reconnect handling, while explicitly acknowledging that background GPS is not guaranteed across all mobile OS/browser combinations.

# 26. UI Design System

Brand personality: reliable, fast, local, trustworthy, professional and friendly. Suggested direction: deep navy/blue primary, warm orange accent, green success and off-white neutral background. Use shared design tokens rather than scattered hard-coded colours.

- Core components: Button, Input, Textarea, Select, Checkbox, Radio, Dialog, Drawer/Sheet, Card, Badge, Avatar, Rating, Price, ServiceCard, ProviderCard, BookingCard, StatusBadge, AddressCard, TimeSlot, MapContainer, FileUpload, EmptyState, ErrorState, Skeleton, Pagination and ConfirmationDialog.

- Reusable components must support disabled/loading states and accessibility.

# 27. Admin Operations and Analytics

- Admin navigation: Dashboard, Bookings, Customers, Professionals, Applications, Services, Categories, Pricing, Payments, Payouts, Refunds, Complaints, Reviews, Promotions, Service Areas, Notifications, Reports, Audit Logs, Settings.

- Operational dashboard: today bookings, active/unassigned/completed jobs, cancellations, open complaints, payment failures and pending professional applications.

- Privacy-conscious product events: service_searched, service_viewed, checkout_started, booking_created, payment_completed, booking_completed, review_created. Never send sensitive personal/payment data to analytics.

# 28. Database Model

```text
Users, UserRoles, CustomerProfiles
ProviderProfiles, ProviderDocuments, ProviderSkills, ProviderServiceAreas, ProviderAvailability
ServiceCategories, Services, ServicePackages, ServicePrices
Addresses, Bookings, BookingAssignments, BookingStatusHistory, BookingLocationEvents
Quotes, QuoteItems, ChangeOrders, JobEvidence
Payments, PaymentAttempts, Refunds, LedgerEntries, ProviderEarnings, Payouts
Reviews, ReviewResponses, Complaints, ComplaintMessages
Notifications, Coupons, Invoices, AuditLogs
```

# 29. Testing and Definition of Done

No feature is complete merely because it compiles.

- Unit tests, integration tests, API/authorization tests and critical E2E tests.

- E2E: customer registration, professional application, browse/book/checkout, professional acceptance, tracking authorization, start OTP, completion, payment confirmation, review, complaint and admin resolution.

- Negative security examples: cross-customer booking access denied; cross-provider payout access denied; unauthenticated admin access denied; expired/replayed OTP denied; tampered amount denied; duplicate webhook creates no duplicate ledger movement.

- Run dependency/security checks for .NET and Node, hardcoded-secret scanning, CORS/config review and production error-page/source-map review.

Definition of Done checklist:

- Code implemented and builds successfully

- Types and validation correct

- Authentication/authorization considered

- Error handling completed

- Relevant tests added and pass

- Loading/mobile/accessibility states considered

- Security reviewed and no secrets included

- Relevant project documentation and PROGRESS.md updated

# 30. Health, Deployment and Operational Readiness

- /health/live and /health/ready; readiness checks required dependencies without exposing secrets.

- Docker development services for PostgreSQL/PostGIS and Redis. Application images use multi-stage builds, non-root execution where practical and no baked-in secrets.

- GitHub Actions: restore, format/lint, build web/API, unit/integration/frontend tests, selected security checks and container build. Deploy only after required checks pass; production supports rollback.

- Environments: Development, Test, Staging, Production with strongly typed .NET configuration and startup validation.

- Observability: request/database/cache/external API latency, error rate, payment/booking failures, job failures and SignalR issues.

- Backups: automated PostgreSQL backups, point-in-time recovery where available, blob recovery/versioning strategy and tested restoration procedure.

# 31. Feature Flags

- LiveTracking

- RenovationProjects

- EmergencyBooking

- ProviderChat

- MarketplacePayout

- WebPush

Use a simple feature-flag approach initially; do not overengineer a distributed flag platform.

# 32. Mumbai Pilot and Rollout

Launch in selected Mumbai localities/postal codes with a geography model that supports Country, State, City, Locality, PostalCode and geographic boundary. Initial categories should emphasize plumbing, electrical, carpentry and appliance repair. Expand only when service-professional density and operational reliability are adequate.

# 33. Legal and Policy Placeholders

- Privacy Policy

- Terms of Service

- Provider Agreement

- Cancellation Policy

- Refund Policy

- Cookie disclosures where applicable

The application may provide these pages and versioning/audit hooks, but legal wording must be reviewed by qualified counsel before production. Do not claim generated legal copy is compliant.

# 34. AI-Assisted Development Operating Procedure

The AI coding agent must work Phase -> Feature -> Component -> Task. It must implement exactly one small logical component or a small, closely related set of files at a time. Do not generate the entire repository or multiple major features in one response.

## 34.1 Mandatory Task Loop

1. Read MASTER_PRD.md and PROGRESS.md.

2. Inspect only the files relevant to the current component.

3. Determine the smallest correct change.

4. Implement one component.

5. Compile or run focused checks.

6. Run relevant tests.

7. Fix regressions introduced by the component.

8. Perform a short security check.

9. Update documentation and PROGRESS.md.

10. Report files created/modified and the exact next component. STOP.

If a provider/token/rate limit occurs, preserve progress, avoid repeated requests, document the unfinished point and resume from that component. Never restart or regenerate the entire implementation.

## 34.2 AI Output Contract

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

## 34.3 Critical AI Guardrails

- Never fabricate successful tests or claim an unexecuted check passed.

- Never weaken auth, authorization, TLS, type checking or security controls merely to make a demo work.

- Never expose secrets; never store plain passwords/raw OTPs.

- Never trust browser payment status or frontend pricing.

- Never make KYC public; never use floating point for money.

- Avoid sweeping repository rewrites and unnecessary large replacement files.

- Prefer correctness, security, maintainability and measurable performance over code volume.

# 35. Implementation Sequence

| Phase | Scope |
| --- | --- |
| Phase 0 - Requirements | Read PRD; map dependencies/high-risk areas; finalize architecture; no broad code generation. |
| Phase 1 - Foundation | Repository, .NET solution, Next.js, PostGIS, Redis, Docker Compose, configuration, logging, health checks, CI foundation. |
| Phase 2 - Design System | Tokens, core form/control components, navigation/footer, loading/error primitives. |
| Phase 3 - Identity | User, Identity setup, registration, validation, login/logout, sessions, reset, policies, UI. |
| Phase 4 - Service Catalogue | Category, service, package, admin management, APIs, frontend listing/detail/search. |
| Phase 5 - Professionals | Profile, skills, service areas, availability, verification, application flow, admin review, public profile. |
| Phase 6 - Booking | Address, configuration, availability, scheduling, state machine, matching, assignment, customer/provider UI. |
| Phase 7 - Payments | Gateway abstraction, Razorpay test integration, order, checkout, verification/webhooks, ledger, refund, invoice. |
| Phase 8 - Tracking | Authorization, endpoint, Redis current location, SignalR, customer map, provider tracking, expiration/cleanup. |
| Phase 9 - Trust | Reviews, complaints, evidence, moderation, warranty. |
| Phase 10 - Admin | Build one operations/admin screen at a time. |
| Phase 11 - Security | Full auth/authorization/IDOR/CSRF/CORS/CSP/rate-limit/upload/payment/webhook/secrets/logging/admin review. |
| Phase 12 - Performance | Measure, then tune queries, indexes, cache, bundles, images, maps and API latency. |
| Phase 13 - E2E | Execute complete customer/provider/admin journeys and negative-security flows. |
| Phase 14 - Staging | Deploy staging and perform smoke/security/operational verification. |
| Phase 15 - Production Readiness | Require critical tests, security, backups, monitoring, externalized secrets, HTTPS, production DB, payment readiness, reviewed legal pages and recovery documentation. |

# 36. Documentation Requirements

```text
README.md
docs/architecture/architecture.md
docs/database/schema.md
docs/api/api.md
docs/security/security.md
docs/development/setup.md
docs/deployment/deployment.md
docs/decisions/001-modular-monolith.md ...
PROGRESS.md
```

Each architecture decision record contains Decision, Context, Alternatives, Reason and Consequences. PROGRESS.md tracks Completed, Current, Next and Blocked items so AI sessions can resume without rereading or regenerating the full repository.

# 37. Initial AI Starting Instruction

When an AI coding agent first receives this PRD, it must not attempt to build the whole application. It must first establish architecture, propose the final repository tree, map domain/database modules and dependencies, create only the initial foundation batch, build/test it, update PROGRESS.md, state one next component and stop.

# 38. Product Roadmap Enhancements

- Emergency service with nearby eligible professionals and premium call-out pricing.

- Saved/favourite professionals and one-tap rebooking.

- Service warranties and reopen-under-warranty flow.

- Masked calling/in-app messaging with evidence retention policy.

- Share booking with family and safety escalation.

- Coupons/referrals/loyalty after core unit economics are validated.

- Demand heatmaps and service-area capacity dashboards for operations.

- Optional mobile-native professional app once browser/PWA limitations, especially background location, justify it.

# 39. Acceptance Principle

The project is successful when customers can reliably discover and book appropriate local professionals, professionals can safely receive and complete work, administrators can operate and resolve the marketplace, money and identity workflows are auditable, and the platform remains secure and performant as it expands. The objective is not maximum code generation. It is incremental delivery of a trustworthy production system.
