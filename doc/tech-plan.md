# Rank Up — Technical Plan

Technical decisions made by the owner on 2026-12-14, after comparing the current API with the
EquinoxProject and AbcCompany reference projects. Product behavior is in
[spec-main-workflow.md](spec-main-workflow.md); earlier remodel decisions are in
[remodel-plan.md](remodel-plan.md). Decisions 22–26, and the changes marked in 8, 11, 14, 17 and 20,
were made the same day while planning the build ([plan-main-workflow.md](plan-main-workflow.md)).

This document lists only what was decided. Anything not written here is still open.

## Guiding directives

- **Lean product.** Prefer the option with less ceremony and fewer moving parts.
- **Fix and update the project first, then build features.** The existing code is put in order before
  the spec's features are implemented.
- **CI/CD is mandatory** in this repository.
- **Open-source, free tooling only.** No paid licenses or paid software services. The servers that run
  the environments may be paid, at the lowest cost that keeps them safe.
- **There is a front end, but no users yet.** The software is still being reshaped, so changing the API
  contract has a low cost now.
- Still valid from [remodel-plan.md](remodel-plan.md): incremental evolution with the system running at
  every step, and Dapper + hand-written PostgreSQL SQL (no EF Core).

---

## Architecture

### 1. Project structure: four projects with a well-structured domain

**Decision:** consolidate the current slice projects (Club, Player, Sport and Tournament, each split
into Domain, Application and Data, plus Core and Background.Service) into four projects —
`RankingUp.Domain`, `RankingUp.Application`, `RankingUp.Infrastructure`, `RankingUp.Api` — plus test
projects, with one folder per context inside each project. The domain must be well structured
(see decision 3).

**Why:**
- Today there are 16 projects for 4 slices; following the spec with the slice pattern would pass 30
  projects.
- The slices are not isolated in practice: `Tournament.Domain` references `Club.Domain` and
  `Player.Domain`, and Application projects reference each other.
- The move is internal and mechanical; it does not change the API contract.

**Rejected:** keeping the slices and adding new ones for each new concept.

### 2. Rich entities

**Decision:** aggregates expose methods that enforce their own rules, and value objects model concepts
such as the match format and game scores. Dapper.Contrib attributes (`[Table]`, `[Computed]`,
`[Write(false)]`, …) may stay on the entities.

**Why:**
- Today business rules live in application services, and updates build a new entity instead of calling
  a method on the loaded one.
- Dapper can populate private setters, so rich entities do not conflict with the persistence choice.
- Keeping the attributes on the entities avoids a second set of persistence classes.

**Rejected:** a pure domain without persistence attributes plus separate persistence classes mapped by
hand (doubles the number of classes).

### 3. Domain structure

**Decision:**
- Folders by context, each holding its aggregate, value objects, domain events, repository interface and
  error catalog:

  ```
  RankingUp.Domain/
    Common/        Entity, AggregateRoot, ValueObject, Notification (code + args), DomainEvent
    Sports/        Sport (read-only)
    Players/       Player (1:1 with the account), opt-in approximate location
    Clubs/         Club, members and roles, membership requests, subscription, location,
                   currency, time zone
    Matches/       Match, games, confirmations, status, context; MatchFormat, GameScore;
                   table tennis rules
    Sessions/      RankingSession, participants, queue, tables; pairing (R21), standings (R26)
    Competitions/  Competition, registrations, waiting list, groups, bracket; group draw,
                   group standings (ITTF), bracket builder
    Ratings/       Rating (player, sport, general | competition); Elo calculator (R31)
  ```

- Domain names are new and in English, while **tables keep their current names** through `[Table]`:
  `Tournaments` → `RankingSession`, `TournamentGame` → `Match`; `TournamentTeam` and `RankingQueue`
  become the session's participants and queue.
- Rules enforced by architecture tests:
  - an aggregate references another only by Id (e.g. a session holds `ClubId`, not a `Club`);
  - no public setters; state changes only through entity methods;
  - pure rules (pairing, standings, Elo, bracket) live in domain services without I/O;
  - the Domain project references no other project.

**Why:**
- Each concept of the spec has one obvious place, and the folders mirror the spec's sections.
- Referencing by Id keeps aggregates independent and each transaction small.
- Pure domain services are the core of the product and are tested directly with the spec's examples.
- Keeping table names avoids a database rename while the code gets clear names.

### 4. Validation with notifications

**Decision:** keep `Notifiable`, but notifications carry an **error code** instead of text (convention in
decision 15). Entities validate their own rules and report them as notifications. The shape of the
input is validated with DataAnnotations, as today.

**Why:**
- The product decision says API errors are returned as codes and translated by the apps.
- Keeps business rules in the domain.
- Needs no new package.

**Rejected:** one FluentValidation validator per command with errors added in handlers
(EquinoxProject/AbcCompany style), which leaves the entities without rules.

### 5. Application layer

**Decision:** keep lean application services. Each use case loads the aggregate, calls its method,
saves it and publishes its events. MediatR is used only for domain events.

**Why:** the spec has around 40 use cases; a command, a validator and a handler for each one is
ceremony a lean product does not need.

**Rejected:** commands and handlers through MediatR for every use case.

### 6. Mapping without AutoMapper

**Decision:** remove AutoMapper and map entities to view models by hand, context by context, during the
project consolidation. The mapping must be organized and easy to find for every view model: each
context has a `Mappings/` folder in the Application project with static extension methods, e.g.
`MatchMappings.ToViewModel()`.

**Why:**
- AutoMapper is pinned to version 12 forever, because newer versions have a commercial license.
- It hides mapping errors until run time.
- With rich entities, explicit mapping shows exactly what each view model exposes.
- One `Mappings/` folder per context puts every mapping of that context in one place, and the Domain
  never knows about view models.

**Rejected:** a static factory on each view model (e.g. `MatchViewModel.From(match)`).

### 7. Domain events and real time

**Decision:**
- Entities collect their domain events; after the commit, the application service dispatches them
  in process (e.g. to SignalR).
- The Elo rating is updated in the **same transaction** that confirms the match.
- The 24-hour auto-confirmation of friendlies runs as a periodic job that queries the database.
- The static in-memory queue (`QueueTaskEvent.Instance`) is replaced by this flow.

**Why:**
- Ratings must never diverge from confirmed results.
- The state lives in the database, so a job that reads it survives restarts without extra
  infrastructure.

**Rejected:** an outbox table with a background dispatcher.

### 8. Authentication

**Decision:** ASP.NET Core Identity **core, without EF Core**: `AddIdentityCore` with `UserManager` and
`SignInManager` over a `Users` table, through a user store written with Dapper (password, email,
lockout and security-stamp stores). We issue the JWT Bearer token ourselves: valid **7 days**, no
refresh token in the MVP. Repeated wrong passwords lock sign-in for a while.

**Why:**
- The spec requires email and password sign-in (R2).
- Identity's core does not depend on EF Core; only its default store does, and EF Core is ruled out.
- Lockout, password rules, email normalization and, later, password-reset and email-confirmation
  tokens come ready instead of being written by hand.
- Ships with ASP.NET Core: no new package besides JWT Bearer; no external provider to pay for.

**Rejected:** an external identity provider; Identity's EF Core store; `MapIdentityApi` (its tokens are
not JWT); a hand-written login with only `PasswordHasher` (the first version of this decision).

---

## Persistence and dependencies

### 9. Database migrations

**Decision:** versioned migrations with **DbUp**, using numbered SQL scripts.

**Why:**
- Every feature in the spec changes the schema, and today there is only
  `Scripts/recreate_database.sql`, which is destructive.
- Keeps hand-written SQL, consistent with the Dapper decision.
- Open source (MIT).

**Rejected:** a home-made script runner.

### 10. PostgreSQL only

**Decision:** support PostgreSQL only. The MySQL and SQL Server strategies, the `DatabaseType` setting
and their packages (`MySqlConnector`, `Microsoft.Data.SqlClient`) are removed.

**Why:**
- The SQL is already PostgreSQL-specific (`FALSE`, `LIMIT/OFFSET`).
- Compose, seed and tests run on PostgreSQL only; the other databases would never be tested.
- Fewer code paths and dependencies.

### 11. Concurrency in the session queue

**Decision:** operations that change a session's queue or tables lock the session row with
`SELECT … FOR UPDATE` for the duration of the transaction.

**Why:**
- Two organizers, or automatic calling (R22), can call the same pair at the same time.
- Simpler than a version column with retries; PostgreSQL does the work.
- The lock and the writes must share one connection, which decision 22 provides.

**Rejected:** optimistic concurrency with a version column.

### 12. MediatR and Dapper.Contrib stay

**Decision:** keep MediatR 12 (only for domain events) and Dapper.Contrib, isolated behind
`BaseRepository`.

**Why:**
- MediatR 12 keeps a free license (Apache 2.0); newer versions are commercial.
- Dapper.Contrib has had no release since 2021 but works; isolating it in `BaseRepository` keeps a
  later replacement cheap.

---

## API contract

### 13. Error response format

**Decision:** keep the current envelope — `{ success, data }` on success and
`{ success: false, errors: [...] }` on failure — with each error as `{ code, args }` instead of text.

**Why:**
- The front end already reads this envelope; only the content of `errors` changes.
- Switching to ProblemDetails would also change success responses or leave two shapes.

**Rejected:** ProblemDetails (RFC 9457).

### 14. One contract break

**Decision:** a single, coordinated contract break, delivered together with authentication. It
includes:
- error codes (decision 13);
- `UserId` taken from the token instead of the request body;
- fixing the legacy names: `UUId`, `Notificacoes`, `ItensPerPage`, `TornamentId`, the SignalR event
  `joinned` and `GetInicialData`;
- routes become **REST resources** (e.g. `POST /api/clubs/{id}/membership-requests`) instead of
  today's action names.

Until then, the legacy names stay as they are.

**Why:**
- There are no users yet, so breaking now costs only front-end work.
- The front end has to change anyway when authentication arrives; fixing the names later would need a
  second break.

**Rejected:** breaking only error codes and `UserId` and keeping the legacy names forever.

### 15. Error code convention

**Decision:** codes follow `context.rule_in_snake_case` — for example `match.game_not_won_by_two` or
`session.dispute_unresolved` — with variable values in `args` (e.g. `{ game: 1 }`). Each context has one
error catalog in the domain (e.g. `MatchErrors`).

**Why:**
- The apps translate codes into the user's language (Portuguese and English at launch), so codes must be
  stable and language-neutral.
- The context prefix shows where an error comes from and prevents two contexts from using the same code.
- snake_case is readable and the same in any language.
- `args` lets translations show values such as a game number without parsing text.
- One catalog per context gives a single source for each code: no typos, and the apps get the full list.
- The API never sends text: the chosen language is kept by the app on each device.

---

## Tests and quality

### 16. Tests

**Decision:** keep **MSTest** and add:
- domain tests that translate the spec's Given/When/Then examples;
- architecture tests with **NetArchTest**;
- integration tests against PostgreSQL using **Testcontainers**.

**Why:**
- MSTest is already in the repository; switching frameworks brings churn without gain.
- Testcontainers runs the same way locally and in CI.
- All tools are open source and free.

**Rejected:** switching to xUnit; FluentAssertions 8 (commercial license); a PostgreSQL service container
configured only in the CI workflow.

### 17. Preparation adjustments

**Decision:** all of the adjustments below are approved. Each one is a small pull request of its own.
No code is written yet.

- Fix `.gitignore` (today `bin/Release` is not ignored).
- `Directory.Build.props` (target framework, Nullable, implicit usings) and `Directory.Packages.props`
  (central package versions), without changing any version.
- A strict `.editorconfig`: unused usings and unused variables are build errors.
- Turn Nullable on in every project, gradually.
- A global exception handler: unexpected errors return 500 without internal details, replacing the
  56 `catch` blocks that return `ex.Message`.
- Dockerfile: restore cache, non-root user. The published image targets `linux/amd64` only, the
  architecture the environments use (changed from multi-arch while planning: arm64 builds run under
  emulation and would spend CI minutes for nothing).
- CORS and Swagger read from configuration; Swagger off in production.
- `TimeProvider` and UTC dates, so the 24-hour auto-confirmation and registration windows can be tested.
- Remove Magic: The Gathering from the seed and the enum (already a product decision).
- Update `CLAUDE.md`, `AGENTS.md` and `README` after the consolidation.

**Why:** each item removes a concrete problem found in the current code, and small pull requests keep
the system running and every change easy to review.

---

## CI/CD

### 18. Repository visibility

**Decision:** the repository is **public** (changed on 2026-12-17; it was "private for now"), and `main`
is protected.

**Protection of `main`:**
- Changes enter only through a pull request (no approval required: there is a single maintainer).
- The CI checks "Build, test and format" and "Docker image (linux/amd64)" must pass.
- Force pushes and deleting the branch are blocked.

**Why:**
- On public repositories GitHub Actions minutes are free and protected branches are available, so
  "only merge with green CI" is enforced by GitHub instead of by discipline.
- Nothing about the infrastructure is versioned (decision 24), so making the code public reveals no
  environment, host or secret.

### 19. CI gates

**Decision:** a pull request passes only when all of these pass:
- build in Release;
- tests: unit, architecture and integration;
- formatting (`dotnet format --verify-no-changes`);
- no vulnerable package with high or critical severity;
- Docker image build.

**Nothing is published or deployed unless every check passes.**

**Why:** a broken build or a known vulnerability must never reach an environment.

### 20. Continuous deployment

**Decision:**
- After every check passes on `main`, the API is deployed automatically to a staging/dev environment.
- The image is published to **GitHub Container Registry (GHCR)**, within the free quota that private
  repositories have.
- DbUp migrations run **before each deploy**; if they fail, the deploy does not happen.
- Production deployment is left for later.
- Where the environments run and how they receive new versions are documented **only** in a local
  infrastructure document that is never versioned (decision 24). The repository's side is limited to
  publishing the image, tagged with the commit and with the environment's moving tag (`staging`).

**Why:**
- Every merged change is exercised in a running environment right away, using free tooling only.
- GHCR lives next to the repository and the CI, with no extra account or cost.
- Running migrations first means the new version never starts against an old schema.
- There are no users yet, so a production environment is not needed now.

### 21. Dependency updates

**Decision:** enable Dependabot for NuGet packages, GitHub Actions and the Docker base images, checking
weekly. Minor and patch updates are grouped in one pull request; major updates need the owner's
approval. Major updates of .NET itself (the `dotnet/*` images and `Microsoft.Extensions.*`) are ignored:
the project stays on .NET 10 LTS, and moving to a new .NET major is its own decision (owner,
2026-12-17).

**Why:**
- Keeping the project updated is part of fixing it before the features.
- Security alerts reach the repository without anyone looking for them.
- Major versions can change licenses (as AutoMapper and MediatR did) or break the code, so they are
  never merged automatically.

**Major updates reviewed** (evidence: each pull request's branch merged with `main` in a separate worktree;
`dotnet list package --include-transitive` compared with `main`; Release build, tests, `docker compose`
smoke check and `/swagger/v1/swagger.json` compared with `main`):

- **Swashbuckle.AspNetCore 10.3.1 → 11.0.1 (#31) — take it now** (owner decision pending, 2026-12-17).
  - Changes only Swashbuckle and `Microsoft.OpenApi` (2.7.5 → 3.11.0). v11 targets .NET 10 and 11 and keeps
    generating OpenAPI 3.0 by default; 3.1/3.2 are opt-in.
  - Our code: build 0 warnings, 20/20 tests, smoke OK, and the generated `swagger.json` is identical to
    `main`. None of v11's breaking changes (media types, XML, schema `Example`, ReDoc 3) touches our code.
  - Why now: risk low and nothing to migrate today. Step 3.4 adds the JWT scheme to Swagger; writing it
    against `Microsoft.OpenApi` 3 avoids migrating that code later. Swagger is off in Production (1.3).
- **Npgsql 10.0.4 → 11.0.0 (#34) — wait for the move to .NET 11** (owner decision pending, 2026-12-17).
  - Npgsql 11 targets `net10.0`, and none of its breaking changes applies to us (no multiplexing, no
    large-object API, no `Npgsql.DependencyInjection`, no `Application Name` in the connection string).
    Build, tests and smoke pass.
  - But it raises `Microsoft.Extensions.DependencyInjection.Abstractions` and
    `Microsoft.Extensions.Logging.Abstractions` from 10.x to 11.0.0 and adds
    `System.Diagnostics.DiagnosticSource` 11.0.0 to a .NET 10 app. This decision keeps `Microsoft.Extensions.*`
    on .NET 10 until moving to a new .NET major is decided, so taking Npgsql 11 alone would bypass that rule
    through a transitive dependency.
  - Gains for us are small (bug fixes, among them resetting the connection when it closes inside a
    `TransactionScope`, which step 3.2 removes anyway). Npgsql's majors follow the .NET majors, so Npgsql
    11 goes with the .NET 11 decision. Until then Npgsql stays on 10.x; Dependabot still proposes any 10.x
    minor or patch release. Revisit if NuGet Audit flags Npgsql 10 or when step 3.1 adds
    `dbup-postgresql` and it needs a newer Npgsql.

---

## Decisions added while planning the build

### 22. Unit of work instead of `TransactionScope`

**Decision:** each use case runs on one connection with one explicit PostgreSQL transaction
(`IUnitOfWork`), shared by every repository it calls. `TransactionScope` is no longer used.

**Why:**
- Today reads open a new connection each and writes use another; two connections inside one
  `TransactionScope` escalate to a distributed transaction, which .NET does not support on Linux.
- `SELECT … FOR UPDATE` (decision 11) only protects anything if the lock and the writes share the same
  connection and transaction.
- An explicit transaction is easier to follow than an ambient one.

**Rejected:** keeping `TransactionScope` with one shared connection per request (works only if the
connection happens to be opened inside the scope — easy to break without noticing).

### 23. Test packages

**Decision:** `Microsoft.AspNetCore.Mvc.Testing` (`WebApplicationFactory`, for the automated journeys
that replay the spec through the API) and `Microsoft.AspNetCore.SignalR.Client` (to test live updates,
R25) are approved. Both are MIT and from Microsoft.

**Why:** without them the spec's journeys and R25 could only be checked by hand.

### 24. Infrastructure stays out of the repository

**Decision:** how environments are hosted, reached, backed up and updated is written only in a local
document ignored by git (`/infra/` in `.gitignore`). Versioned files only refer to it. Secrets are in
neither: they live in a password manager and in the environments.

**Why:** the owner does not want the infrastructure described in the repository; it also keeps the
deployment workflow free of anything that reveals how servers are reached.


### 25. Geocoding happens in the web app

**Decision:** the web app turns a club's address into a map point with its map widget, and the admin
adjusts the pin (R9). The API stores the address and the point; it calls no geocoding service.

**Why:** no paid or rate-limited service in the API, and the admin confirms the point by eye anyway.

### 26. Feature order follows dependencies

**Decision:** the main workflow is built in this order: Clubs → Matches → Ratings → Sessions →
Competitions → Discovery (phase 5 of [plan-main-workflow.md](plan-main-workflow.md)).

**Why:** each feature only uses what the ones before it built, so every step can be checked end to end.
