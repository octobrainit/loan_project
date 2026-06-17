# Architecture & Design Rationale — Loan Management System

This document is the **reasoning line** behind the solution. It is intentionally
written as a narrative — the same order in which the decisions were actually made —
so a reviewer can follow *why* each choice was taken, not just *what* was built.

It also documents, transparently, **how the solution was produced**: it was designed
and implemented in a pair-programming session with an AI assistant, using
**chain-of-thought** and **few-shot** prompting techniques (see §2). That is part of
the deliverable on purpose — efficient, deliberate use of AI tooling is a skill in
itself, and ownership of every decision stayed with the engineer.

---

## 1. The problem and how it was read

The challenge asks for a **Loan Management System**: a .NET Core (C#) REST API plus a
basic Angular front-end consuming it.

Functional requirements distilled from the brief:

- `POST /loans` — create a loan.
- `GET /loans/{id}` — retrieve one loan.
- `GET /loans` — list loans.
- `POST /loans/{id}/payment` — deduct from `currentBalance`.
- Entity shape: `amount`, `currentBalance`, `applicantName`, `status` (`active | paid`).
- Entity Framework Core + SQL Server, with seed data.
- Unit/integration tests (xUnit/NUnit).
- Dockerized backend + Docker Compose.
- A README with setup instructions.
- Front-end: at minimum a table listing loans.

Evaluation criteria (explicit in the brief): **code quality** (clean architecture,
modularization, best practices), **functionality**, **security**, **testing
coverage**, **basic DevOps**. Bonus: structured logging/error handling,
authentication, and a GitHub Actions pipeline.

The brief also says to **respect and extend the existing scaffold** ("a replica of the
Fundo codebase"). The scaffold is an ASP.NET Core app targeting **.NET 6** using the
classic `Startup` hosting pattern, with namespace `Fundo.Applications.WebApi` and a
test project `Fundo.Services.Tests` (xUnit + Moq + FluentAssertions + Mvc.Testing). It
ships a single stub controller (`GET /loan → 200`). Every decision below preserves
those constraints and treats the brief as a *floor*, not a ceiling.

---

## 2. Method — how this solution was designed (AI-assisted)

The design was produced with deliberate prompting technique, which is worth making
explicit because it shaped the quality and speed of the result:

- **Chain-of-thought (CoT).** Each architectural decision was reasoned step by step
  and *confirmed before any code was written*. The session repeatedly used a
  "show me you understood" checkpoint: the approach was restated in full
  (entity → handler → middleware → HTTP response) and validated against the goals
  before committing to implementation. This caught design issues on paper instead of
  in code — for example the read/write context split and the Google/Keycloak issuer
  problem (§3.13) were both resolved before a line was shipped.

- **Few-shot.** At every decision point, concrete *code exemplars* were written first
  to anchor the implementation — the `RaiseError`/`RaiseErrorIf` exception pattern,
  the rich `Loan` entity with a `Create` factory, the orchestration-only handler, and
  the custom mediator. The final code follows those exemplars consistently, which is
  exactly what few-shot examples are for: a stable template the rest of the codebase
  imitates.

- **Sub-agents for parallelism and focus.** Implementation was fanned out to focused
  agents (backend, frontend, infrastructure) working from one shared API contract,
  then a dedicated review agent did a compile-correctness pass. Small, consistent
  units of work, then verification.

The rest of this document is the chain-of-thought itself, frozen in writing.

---

## 3. The decision log (in the order it happened)

### 3.1 Stack & framework
.NET 6 backend (matching the scaffold) + Angular 19 front-end. Targeting `net6.0` is a
deliberate choice to honor the "extend the existing architecture" instruction and to
match the pinned Docker images. (.NET 6 is past end-of-life; see §7 for how that is
handled and the trivial upgrade path.)

### 3.2 Vertical Slice Architecture (VSA)
Code is organized **by feature/use-case**, not by technical layer. Instead of
spreading one feature across `Controllers/`, `Services/`, `Repositories/`, each slice
(`CreateLoan`, `ListLoans`, `GetLoanById`, `MakePayment`) is self-contained: its
request, handler, validator and response live together. Changing one feature does not
ripple across horizontal layers. This pairs naturally with CQRS (writes = commands,
reads = queries).

### 3.3 A custom mediator instead of MediatR
Recent MediatR versions moved to a **commercial license**. To avoid a paid dependency
in a take-home — and to demonstrate understanding of the pattern itself — a minimal
mediator lives in a reusable `Fundo.Abstractions` library:

- `IRequest<TResponse>`, `IRequestHandler<TRequest,TResponse>`, `ISender`.
- `IPipelineBehavior<TRequest,TResponse>` for cross-cutting concerns.
- `Mediator` resolves the handler from DI and composes the behaviors around it
  (registration order, handler innermost), caching the per-request reflection so it
  happens once.
- `AddMediator(...)` scans the assembly and registers handlers + behaviors.

Controllers stay thin: they build a request and call `ISender.Send(...)`. The same
mechanism powers the **ValidationBehavior** (FluentValidation) and **LoggingBehavior**
(Serilog) — exactly the cross-cutting bonuses the brief rewards.

### 3.4 DDD with a rich domain model
No business rule escapes the domain. Entities expose **`private set`** properties, a
**private constructor** (for EF materialization), and a **factory** `Create(...)`.
Behavior lives on the entity (`Loan.RegisterPayment(amount)`), which enforces its own
invariants and state transitions (`Active → Paid` when the balance reaches zero).
**Handlers only orchestrate**: load/create the aggregate, invoke a domain method,
persist, map the response. They contain no business logic.

### 3.5 Errors without `throw` at the call sites + fail-fast
Two refinements were applied to the error model:

- **No `throw` keyword at call sites.** The only `throw` statements live inside static
  guards — `DomainValidationException.RaiseError(...)`, `RaiseErrorIf(...)`,
  `BusinessRuleException.RaiseErrorIf(...)`, and a **handler-level**
  `NotFoundException.RaiseErrorIf(...)` invoked exactly like the domain ones. The
  guards use `[DoesNotReturnIf(true)]` so the compiler's null-flow analysis knows the
  value is non-null afterwards (no `!`, no warning, no allocation).
- **Fail-fast in factories.** `Loan.Create(...)` checks invariants one by one and
  raises on the first violation — no intermediate `List` allocation, no "count > 0"
  check. The domain is the last line of defense: even if a request validator is ever
  forgotten, the domain still refuses to build an invalid aggregate.

### 3.6 The end-to-end request flow
`Controller (thin)` → `ISender` → `ValidationBehavior` → `LoggingBehavior` →
`Handler (orchestration)` → `Domain (invariants/behavior)` → `EF Core` →
`struct response` → back through the pipeline. Any `AppException` is translated by a
single middleware into an **RFC 7807 ProblemDetails** payload carrying an
`errors: string[]` extension, which the front-end surfaces to the user.

### 3.7 EF Core tuned for throughput (~150 req/s target)
- **Reads** never track and always **project**: `AsNoTracking()` +
  `.Select(... => new LoanListItem(...))` so SQL returns only the needed columns and
  never materializes the rich entity. Filters (`Where`) and paging (`Skip/Take`) are
  pushed to the database; sorting uses a **whitelist** (no arbitrary expression
  building) so it stays index-friendly and injection-safe.
- **Writes** load the aggregate tracked by primary key, mutate via the domain, and
  `SaveChangesAsync`.
- Contexts are registered **scoped** (one per request); everything is `async` with
  `CancellationToken` end-to-end. (`AddDbContextPool` is an easy follow-up; it is kept
  off so the integration tests can cleanly swap in a per-request in-memory store.)

### 3.8 Struct DTOs to avoid heap allocation
All outputs (`LoanResponse`, `LoanListItem`, `PagedResult<T>`) are
`readonly record struct`. In a list projection each item is stored inline in the
backing array (one allocation for the list, none per row), which matters on the read
hot path.

### 3.9 CQRS with two DbContexts + a build-breaking guard
Reads and writes use **different contexts**, separated by interface:

- `IReadDbContext` — exposes `IQueryable<Loan>` only, `NoTracking` globally; used by
  query handlers. It does not even expose `SaveChanges`.
- `IWriteDbContext` — tracking + unit of work; used by command handlers.

CQRS markers (`IQuery`/`ICommand`/`IQueryHandler`/`ICommandHandler`) constrain
responses to `struct` at compile time. To stop a query from ever touching the write
context, **two** guards enforce the rule:

1. A **Roslyn analyzer** (`FUNDO001`, severity *Error*) — a query handler that
   depends on `IWriteDbContext` fails `dotnet build` with a red squiggle in the IDE.
2. A **NetArchTest architecture test** — the same rule is asserted in `dotnet test`,
   so CI breaks even if someone suppresses the analyzer. Defense in depth, on purpose.

### 3.10 Response compression
Brotli + Gzip are enabled (`CompressionLevel.Fastest` to protect CPU under load) for
`application/json` to cut network traffic — complementing the struct/projection work.
Security note: compression over HTTPS is only enabled because the auth token lives in
the `Authorization` header, never reflected into the response body (avoiding the
BREACH class of issue).

### 3.11 Structured logging for troubleshooting
Serilog writes **compact JSON to stdout** (container-friendly). Every log line is
enriched with a `CorrelationId` (read from / echoed to `X-Correlation-Id`), the
`TraceId`/`SpanId` (W3C), the request name (from `LoggingBehavior`) and the
application name — so a single request can be traced end-to-end across containers in a
distributed monolith.

### 3.12 Conventions
English identifiers; descriptive names (no single letters — `cancellationToken`, not
`ct`); self-documenting code with comments reserved for genuinely non-obvious spots;
one responsibility per file for easy navigation.

### 3.13 Authentication — Keycloak + Google federation, transparent login
Authentication uses **Keycloak** as the identity provider with **Google configured as
an Identity Provider (broker)**. The login screen has a single **"Login with Google"**
button; it starts the OIDC Authorization Code + PKCE flow with `kc_idp_hint=google`,
which skips the Keycloak login page and goes **straight to Google** (transparent
login). The API only **validates** the resulting JWT (`AddJwtBearer`) and protects the
`/loans` endpoints with `[Authorize]`.

A subtle but important detail solved here: **issuer consistency vs. Google's redirect
rules.** Google only accepts `https://` or `http://localhost` redirect URIs, so the
whole stack uses `http://localhost:8080` for Keycloak. But inside Docker the API
cannot reach `localhost:8080`. The fix: the API fetches OIDC metadata and signing keys
over the **internal** address (`Keycloak__MetadataAddress = http://keycloak:8080/...`)
while validating the **public** issuer
(`Keycloak__Authority = http://localhost:8080/realms/fundo`). Realm keys are
host-independent, so signatures validate and the issuer check passes — with **no
`/etc/hosts` edit required**.

### 3.14 Front-end — feature-oriented with a small design system
Angular 19, standalone components, `OnPush`, strict typing. Structure:

- `core/` — auth (OIDC via `angular-oauth2-oidc`), route guard, bearer interceptor,
  a ProblemDetails→snackbar error interceptor.
- `shared/` — reusable UI primitives (status badge, page header, confirm dialog).
- `features/loans/` — model, `LoanService`, the loans page (Material table with
  **server-side** paging/sorting and a status filter), plus create and payment
  dialogs.
- `pages/login/` — the single-button login screen.

Operations available after login: list (paged/sorted), create, pay, and logout.

### 3.15 Full-stack Docker Compose
`docker compose up -d --build` brings up the **entire** system — SQL Server, a realm
renderer (injects Google secrets at runtime via `envsubst`), Keycloak, the API, and
the Angular front-end served by nginx. Nothing has to be started separately.

### 3.16 Testing, coverage, and CI
- **Unit** tests for the domain (every invariant/branch), the handlers, the pipeline
  behaviors, and the exception guards.
- **Integration** tests boot the real app via `WebApplicationFactory`, swap SQL Server
  for EF Core In-Memory, and install a test authentication scheme so `[Authorize]`
  passes — exercising the controller end-to-end (create, list, get, 404, pay, 409,
  validation 4xx).
- **Architecture** test enforces the CQRS boundary (§3.9).
- Target: **≥90% line coverage** (measured via coverlet), with `Program`/`Startup`
  excluded as composition roots.
- **GitHub Actions** restores, builds in Release (which also runs the FUNDO001
  analyzer and the architecture test), and runs the tests with coverage.

---

## 4. Resulting structure

### Backend (`backend/src`)
```
Fundo.Abstractions/                 # reusable, framework-agnostic
  Messaging/   IRequest, IRequestHandler, RequestHandlerDelegate,
               IPipelineBehavior, ISender, Unit, Mediator
  Cqrs/        IQuery, ICommand, IQueryHandler, ICommandHandler
  Exceptions/  AppException, DomainException, DomainValidationException(422),
               BusinessRuleException(409), NotFoundException(404),
               RequestValidationException(400)
  DependencyInjection/  MediatorRegistration (AddMediator)

Fundo.Analyzers/                    # netstandard2.0 Roslyn analyzer
  QueryHandlerWriteContextAnalyzer  # FUNDO001 (Error)

Fundo.Applications.WebApi/
  Domain/Loans/                     Loan (rich), LoanStatus
  Infrastructure/Persistence/       IReadDbContext, IWriteDbContext,
                                    LoanReadDbContext, LoanWriteDbContext,
                                    Configurations/, Seed/, DatabaseInitializer
  Infrastructure/Authentication/    KeycloakAuthenticationExtensions
  Common/Behaviors/                 ValidationBehavior, LoggingBehavior
  Common/ErrorHandling/             ExceptionHandlingMiddleware
  Common/Logging/                   CorrelationIdMiddleware, TraceIdentifierEnricher
  Features/Loans/                   CreateLoan, MakePayment, GetLoanById,
                                    ListLoans, Shared (struct DTOs + mappers)
  Controllers/                      LoansController (thin)
  Program.cs, Startup.cs, appsettings*.json

Fundo.Services.Tests/
  Unit/{Domain, Features, Abstractions}
  Integration/{CustomWebApplicationFactory, TestAuthenticationHandler, endpoint tests}
  Architecture/  CqrsBoundaryTests (NetArchTest)
```

### Front-end (`frontend/src/app`)
```
core/{auth, http}      shared/{ui, material}      features/loans/{models, services,
pages/loans-page, components/*}      pages/login      environments/
```

### Infrastructure (repo root)
```
backend/Dockerfile          # sdk:6.0 -> aspnet:6.0
frontend/Dockerfile         # node:20 build -> nginx (SPA fallback)
docker-compose.yml          # sqlserver + keycloak-config + keycloak + api + frontend
infra/keycloak/realm-fundo.template.json
.github/workflows/backend-ci.yml
Makefile, scripts/verify-local.sh
```

---

## 5. Request lifecycle & error mapping

```
HTTP → LoansController → ISender.Send
        → ValidationBehavior (FluentValidation, request shape → 400)
        → LoggingBehavior (Serilog: name + elapsed)
        → Handler (orchestration only)
        → Domain (invariants & state, fail-fast guards)
        → EF Core (write: tracked by PK | read: AsNoTracking + projection)
        ← struct response
ExceptionHandlingMiddleware maps any AppException → ProblemDetails { errors[] }
```

| Exception | HTTP | Raised when |
| --- | --- | --- |
| `RequestValidationException` | 400 | request shape invalid (FluentValidation) |
| `DomainValidationException` | 422 | domain invariant broken (e.g. amount ≤ 0) |
| `BusinessRuleException` | 409 | business rule conflict (overpayment, already paid) |
| `NotFoundException` | 404 | aggregate not found (handler-level) |
| *(unhandled)* | 500 | unexpected — logged with correlation id |

---

## 6. Security considerations

- All `/loans` endpoints require a valid Keycloak-issued JWT (`[Authorize]`).
- Token lives in the `Authorization` header, never in the response body (safe to
  compress over HTTPS).
- Secrets (SQL password, Google client id/secret, Keycloak admin) come from
  environment variables / `.env`, which is gitignored; only `.env.example` is tracked.
- Request validation (FluentValidation) + domain invariants provide defense in depth.
- Audience validation is intentionally relaxed for the demo; issuer, lifetime and
  signature are validated. Production would enable audience validation with a proper
  client scope/mapper.

---

## 7. Runtime / framework note

The solution targets **.NET 6** to honor the scaffold and the pinned Docker images.
.NET 6 is end-of-support, so the SDK prints `NETSDK1138`; this is silenced via
`CheckEolTargetFramework=false` in `backend/src/Directory.Build.props` and is purely
advisory — the code builds on a newer SDK (it was developed against the .NET 10 SDK)
and runs inside the `sdk:6.0` / `aspnet:6.0` containers. An early experiment to migrate
the runtime to a newer LTS was reverted to keep the deliverable consistent with the
brief; bumping the TFM (and the four Docker/CI image tags) is a one-line-per-file
change if desired.

---

## 8. Running it locally

See **README.md** for the full walkthrough (Google OAuth credentials, `.env`,
`docker compose up`, login). Quick reference via the `Makefile`:

- `make up` — build & start the whole stack (frontend, api, keycloak, db).
- `make test-docker` — build + tests + coverage inside a `sdk:6.0` container (no local
  SDK required).
- `make verify` — backend tests + front-end build, the pre-commit gate.

> Apple Silicon (M1/M2/M3): SQL Server has no arm64 image, so the `sqlserver` service
> pins `platform: linux/amd64` and runs under Rosetta emulation. A native arm64,
> SQL-Server-compatible alternative is `mcr.microsoft.com/azure-sql-edge`.

---

## 9. Trade-offs & what I would do with more time

- **Audience validation** enabled with a dedicated Keycloak client scope/mapper.
- **Migrations** committed (the demo seeds via an initializer for one-command startup);
  a production setup would ship EF migrations and run them on deploy.
- **Idempotency** on `POST /loans/{id}/payment` (e.g. an idempotency key) to make
  payments safe under retries.
- **Observability**: export the existing W3C trace context to OpenTelemetry/OTLP.
- **Front-end**: a "use a local account" path for the seeded Keycloak `demo` user, and
  e2e tests (Playwright) for the login → list → pay flow.
- **Read scaling**: the read context is already isolated, so pointing it at a SQL Server
  read replica is a configuration change, not a code change.

---

## 10. Implementation journey — what we improved and the obstacles we resolved

The solution was built iteratively in an AI pair-programming session. This section
records, in the spirit of the brief's request to document *challenges faced and
improvements made*, both the enhancements layered on top of the requirements and the
concrete engineering obstacles encountered and how each was resolved.

### 10.1 Improvements delivered beyond the brief
- **Architecture**: Vertical Slice + DDD rich domain, a custom mediator + pipeline
  behaviors (avoiding the now-commercial MediatR), and CQRS with read/write contexts.
- **Integrity guards**: domain invariants with fail-fast guards and no `throw` at call
  sites, plus a Roslyn analyzer (`FUNDO001`) *and* an architecture test that break the
  build if a query touches the write context.
- **Performance posture** (~150 req/s mindset): `struct` DTOs, `AsNoTracking` +
  projection on reads, scoped contexts, and Brotli/Gzip response compression.
- **Observability & security**: structured JSON logging with a correlation id + W3C
  trace id; Keycloak + **Google federated, transparent login** (well beyond a simple
  JWT), with secrets kept out of source control.
- **DevOps & DX**: one-command full-stack `docker compose up` (including the front-end
  in nginx), a GitHub Actions CI pipeline, a `Makefile`/verification script, and a
  ≥90% coverage target with integration tests that need no external services.
- **UX/UI**: a research-grounded refinement pass (design tokens for spacing/type/
  color/elevation, a card-based dashboard with summary stats, a polished data table,
  status pills, and clear inline/snackbar messaging) informed by Refactoring UI,
  Nielsen Norman Group, Pencil & Paper and fintech-dashboard best practices.

### 10.2 Obstacles encountered and how they were resolved

| Obstacle | Resolution |
| --- | --- |
| An early **.NET 10 migration** detour left the runtime inconsistent with the scaffold | Reverted to **net6.0** everywhere (csproj, Dockerfiles, CI, compose); silenced the EOL advisory with `CheckEolTargetFramework=false`. |
| **`NU1605`** package downgrade in the analyzer project (CodeAnalysis.CSharp 4.11 → Analyzers 3.3.3) | Pinned `Microsoft.CodeAnalysis.CSharp 4.0.1` + `Analyzers 3.3.3` (the net6/VS2022 Roslyn floor). |
| **`CS0234`** — `JwtBearer` namespace not found | Added the `Microsoft.AspNetCore.Authentication.JwtBearer` 6.0.36 package (it is not in the shared framework). |
| **`CS0114`** — `LoanWriteDbContext.SaveChangesAsync` hid the base method | Removed the redundant override; the inherited `DbContext.SaveChangesAsync` already satisfies `IWriteDbContext`. |
| **`CS1061`** — `ConfigureTestServices` not found | Added `using Microsoft.AspNetCore.TestHost;` in the integration test factory. |
| Build warnings (the goal was **zero**) | `CS0618` (obsolete `UseSerilog` on `IWebHostBuilder`) → switched `Program` to the generic host (`Host.CreateDefaultBuilder().UseSerilog().ConfigureWebHostDefaults(...)`); `NETSDK1138` (EOL) → `Directory.Build.props`. |
| **Keycloak + Google issuer mismatch** (browser vs. in-container hostname; Google rejects non-`localhost` `http` redirect URIs) | The API fetches OIDC metadata/keys over the internal `Keycloak__MetadataAddress` (`http://keycloak:8080/...`) while validating the public `Keycloak__Authority` (`http://localhost:8080/realms/fundo`). The whole stack uses `localhost`, so **no `/etc/hosts` edit is needed** and the single Google redirect URI is `http://localhost:8080/realms/fundo/broker/google/endpoint`. |
| `docker compose` only started the backend | Added a **`frontend`** service (multi-stage build → nginx with SPA fallback) so one command brings up the entire system. |
| **Apple Silicon (M2)**: SQL Server has no arm64 image | Pinned `platform: linux/amd64` on the `sqlserver` service (runs under Rosetta); documented `mcr.microsoft.com/azure-sql-edge` as a native arm64 alternative. |
| A `409` (overpayment) was returned by the API but **not shown** in the UI (the snackbar was hidden behind the open modal) | The dialogs now render the `ProblemDetails.errors` in an **inline banner** (left accent border, error tint) and stay open on error; the global snackbar is top-positioned and styled, with a success variant. |
| The UI looked **bare** | Root cause: no Angular Material theme had been applied (`styles.css` was 67 bytes). Applied the Material 3 `mat.theme()`, then the UX/UI refinement pass in §10.1. |
| The front-end `node_modules` ended up with **Linux binaries** (from CI/sandbox installs) and failed `npm start` on macOS | Clean reinstall on the target machine (`rm -rf node_modules .angular && npm install`), or simply run the front-end via Docker (built inside a Linux container). |
| CI test failures surfaced two **test-harness** issues: unit handler tests saw empty reads, and the integration host failed to build (`Cannot consume scoped DbContextOptions from singleton IDbContextPool`) | Shared a single `InMemoryDatabaseRoot` between the read/write contexts in the unit test factory (so seeded data is visible across the two context types), and switched production to a scoped `AddDbContext` (removing the pool-vs-scope lifetime clash with the test's in-memory override). Product code was correct; both were wiring fixes. |

### 10.3 Verification note (transparent)
The development sandbox could reach npm but **not NuGet or Docker**, so the .NET build,
tests and coverage were verified on the engineer's local **.NET 10 SDK** (compiling the
`net6.0` solution) and are enforced automatically by **GitHub Actions CI**; the Angular
production build was verified locally. Integration tests run against EF Core In-Memory
with a test authentication handler, so the full suite needs no external services.
