# RankingUp — Backend

REST API and SignalR hub for **RankingUp**, a platform for organizing matches, competitions and
sports communities. It connects players, clubs and events, bringing live match tracking,
competition management and player rankings together in one place.

**License:** MIT — Copyright (c) 2026 Leonardo Dalben and Julian Nunes

---

## About the Product

RankingUp targets **club and federated competition**, serving organizers and players equally.
It launches with **table tennis**, on **web and mobile**, for an **international** audience, with
a structure designed to add other sports, each with its own scoring rules, competition formats
and ranking criteria.

### How it will work

1. **Clubs organize.** Any user can create a club. Clubs run Real-Time Ranking sessions and, with a
   subscription, competitions with registration fees paid offline. Federations come later.
2. **Players join clubs.** A player asks to join and the club approves. A player can belong to
   several clubs, and members can get a member price on registrations.
3. **Results follow the official rules.** Games to 11, win by 2; the organizer picks best of 3, 5
   or 7. Each game's score is entered at the end of the match; a result entered by a player needs the
   opponent's confirmation, one entered by the organizer is final. Point-by-point live scoring comes
   later.
4. **Two formats at launch:** groups + knockout, and the **Real-Time Ranking session**, where
   players join a queue and play as tables free up. Singles only; doubles come later.
5. **Every confirmed match updates the player's Elo rating**, in two rankings per sport: a
   competition ranking and a general ranking. Friendlies count in the general ranking only.
6. **Discovery.** Users find nearby clubs and, if they opt in, nearby players, shown by
   approximate distance only. Contact happens outside the app.

Revenue comes from **club subscriptions** and **paid event registrations**.

### Current status

The product is being remodeled incrementally from the existing API.

| Area | Status |
|---|---|
| Clubs, players, sports catalog | Implemented |
| Queue ranking events (players, queue, auto queue, final scores, per-event standings) | Implemented |
| Real-time ranking updates (SignalR) | Implemented |
| Event search by proximity | Implemented |
| Results by game following table tennis rules | Planned |
| Groups + knockout competitions | Planned |
| Competition and general Elo rankings | Planned |
| Club approval flow, nearby clubs and players | Planned |
| Payments and club subscriptions | Planned |
| Accounts: sign-up with a player profile, sign-in with lockout, JWT, `GET /api/me` | Implemented |
| Error codes instead of text (`{ code, args }`, listed in `doc/error-codes.md`) | Implemented |
| Protected writes (every write needs the token; `UserId` comes from it) and REST routes (`doc/api-routes.md`) | Implemented |

Every MVP product and technical decision is recorded (see the docs below); the order of the work is in
the [build plan](doc/plan-main-workflow.md). Deferred features are in
[doc/future-feature.md](doc/future-feature.md).

### Project docs

| Document | Content |
|---|---|
| [doc/briefing.md](doc/briefing.md) | Original product briefing |
| [doc/product-decisions.md](doc/product-decisions.md) | Confirmed product decisions |
| [doc/spec-main-workflow.md](doc/spec-main-workflow.md) | MVP behavior spec with acceptance criteria |
| [doc/future-feature.md](doc/future-feature.md) | Features deferred after the MVP |
| [doc/current-state.md](doc/current-state.md) | What the API implements today vs. the briefing |
| [doc/tech-plan.md](doc/tech-plan.md) | Technical decisions |
| [doc/plan-main-workflow.md](doc/plan-main-workflow.md) | Build plan: from today's code to the main workflow, step by step |
| [doc/checklist.md](doc/checklist.md) | Every check of the build plan and every spec criterion, ticked with evidence |
| [doc/error-codes.md](doc/error-codes.md) | Every error code the API sends, for the apps to translate |
| [doc/api-routes.md](doc/api-routes.md) | The REST routes of step 3.4c: every old route and field and its replacement |
| [doc/business-map.md](doc/business-map.md) | Index of the business by context: rules, code and what is easy to get wrong |
| [doc/clean-code.md](doc/clean-code.md) | Clean code standard for new and touched code |
| [doc/remodel-plan.md](doc/remodel-plan.md) | First remodel phases (superseded by the build plan) |

---

## Tech Stack

| Layer | Technology |
|---|---|
| Runtime | .NET 10 (ASP.NET Core) |
| API | Minimal Hosting Model, Controllers |
| Real-time | SignalR (`/api/rankinghub`) |
| ORM | Dapper + Dapper.Contrib (raw SQL) |
| Mapping | Hand-written extension methods |
| Messaging | MediatR 12 (MIT) |
| Database | PostgreSQL 17 via Npgsql (the only supported database) |
| Accounts | ASP.NET Core Identity core + Dapper store, our own JWT (HS256, 7 days) |
| API Docs | Swashbuckle / Swagger UI (`/swagger`, "Authorize" button) |
| Containerisation | Docker (multi-stage, built from repo root) |

---

## Architecture

Four projects, each with one folder per context (Sports, Clubs, Players, Sessions, Matches):

```
Source/
├── RankingUp.Api                 # Entry point — controllers, SignalR hub, DI wiring, middleware
├── RankingUp.Domain              # Entities, repository interfaces, domain events and services
├── RankingUp.Application         # Application services, view models, mappings, event handlers
└── RankingUp.Infrastructure      # Dapper repositories and SQL, unit of work, migrations, domain event dispatch

Test/
├── RankingUp.Domain.Tests
├── RankingUp.Architecture.Tests  # NetArchTest rules
└── RankingUp.Integration.Tests   # Testcontainers PostgreSQL (needs Docker)
```

`DbFactory` creates the PostgreSQL connections (Npgsql) from `DatabaseContext:ConnectionString`. Each HTTP request
has one unit of work (`IUnitOfWork`): one connection, opened on first use and shared by every repository. Write use
cases run inside an explicit transaction (`BeginTransactionAsync()` … `CommitAsync()`); reads run without one.

Errors never carry text: a refused request answers `{ success: false, errors: [{ code, args }] }`, with codes from
one catalog per context ([doc/error-codes.md](doc/error-codes.md)); the apps translate them.

Soft-delete is implemented via an `IsDeleted` flag — `DeleteAsync<T>` intentionally calls
`CoreUpdateAsync` rather than a physical DELETE.

---

## Prerequisites

- [Docker](https://docs.docker.com/get-docker/) with Compose (recommended path)
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) for local builds and tests

---

## Running Locally

### 1. Start the Docker stack (recommended)

The repository ships a PostgreSQL 17 + API Compose stack. A one-shot `migrate` service (same image as the API)
runs `migrate --seed` first: it applies the pending migrations and the demo data, then exits; the API starts only
after it succeeds and is exposed on port `8080`.

```bash
cp .env.example .env
docker compose up --build --detach --wait
```

Verify it is ready:

```bash
curl http://localhost:8080/health/ready
```

Endpoints:

- API: `http://localhost:8080`
- Swagger UI: `http://localhost:8080/swagger`
- Health: `http://localhost:8080/health/live` and `http://localhost:8080/health/ready`
- SignalR Hub: `http://localhost:8080/api/rankinghub`
- PostgreSQL: `localhost:5432` (credentials from `.env`)

`.env` must set `JWT_SIGNING_KEY` (at least 32 bytes, e.g. `openssl rand -base64 48`): the API refuses to start
without it.

The migrations create the only sport, table tennis; the demo data (`migrate --seed`) adds one club and two players. The routes are REST resources
(`/api/clubs`, `/api/sessions/{id}/participants`, …); every write needs `Authorization: Bearer {token}` from
`POST /api/tokens`, and every read except `GET /api/me` is public. The old action-name routes and their replacements
are in [doc/api-routes.md](doc/api-routes.md). To walk through a whole session by hand, run
`Test/Journeys/ranking-session.http` (VS Code REST Client) against the stack; its automated twin runs in
`dotnet test` (the end-to-end check that replaced `Scripts/smoke_local.sh` in step 3.4c).

Reset the database and reseed from scratch (destroys local data). A volume created before step 3.1 has no
`schemaversions` table and must be reset once this way:

```bash
docker compose down --volumes
docker compose up --build --detach --wait
```

The `docker compose` commands must run from the **repository root**; the API image is built with
the repo root as its Docker context.

### 2. Run against a database outside Docker

Set the connection string via [User Secrets](https://learn.microsoft.com/en-us/aspnet/core/security/app-secrets)
(never commit it):

```bash
cd Source/RankingUp.Api
dotnet user-secrets set "DatabaseContext:ConnectionString" "Host=localhost;Port=5432;Database=rankingup;Username=rankingup;Password=your_password"
```

That connection string is the only database setting: PostgreSQL is the only supported database. The API also needs
the JWT signing key (at least 32 bytes), likewise never committed:

```bash
dotnet user-secrets set "Jwt:SigningKey" "$(openssl rand -base64 48)"
```

```bash
dotnet restore
dotnet run --project Source/RankingUp.Api -- migrate --seed   # apply migrations + demo data, then exit
dotnet run --project Source/RankingUp.Api
```

`migrate` alone applies only the schema migrations; `--seed` is refused outside the `Development` environment.

The API will be available at:

- HTTP: `http://localhost:5216`
- HTTPS: `https://localhost:7056`
- Swagger UI: `https://localhost:7056/swagger`
- SignalR Hub: `https://localhost:7056/api/rankinghub`

Allowed CORS origins come from `Cors:AllowedOrigins`: `appsettings.Development.json` allows `http://localhost:5173`
(Vite frontend dev server); `appsettings.json` allows none. Swagger is served in every environment except Production.

---

## Running Tests

```bash
dotnet test RankingUp.sln
```

Three test projects:

- `RankingUp.Domain.Tests` — domain rules (today the session clock tests, with a hand-written `FakeTimeProvider`).
- `RankingUp.Architecture.Tests` — NetArchTest rules for the dependency direction between the four projects and
  naming; the error catalog rules (code format, uniqueness, `doc/error-codes.md` in sync).
- `RankingUp.Integration.Tests` — needs Docker: Testcontainers starts PostgreSQL 17 and builds it through the same
  migrations (`migrate --seed`); also the unit of work and domain event dispatch tests, the `migrate` command checks and the view model validation.
  The automated journeys (`Journeys/`: "Sign up", error codes, protected writes, "Ranking session") host the real
  API with `WebApplicationFactory`; their manual twins are the `.http` files in `Test/Journeys/` (VS Code REST
  Client).

`dotnet build` fails on unused usings and variables (`.editorconfig`); formatting is checked with
`dotnet format RankingUp.sln --verify-no-changes`. CI (`.github/workflows/ci.yml`) runs restore with NuGet Audit,
the Release build, all tests, the format check and a `linux/amd64` Docker build on every pull request.

---

## Open-Source Dependencies

All runtime dependencies are open-source with permissive licenses.

| Package | Version | License | Notes |
|---|---|---|---|
| MediatR | 12.5.0 | Apache-2.0 | Pinned to 12.x — 13+ requires commercial license |
| MediatR.Contracts | 2.0.1 | Apache-2.0 | Used by the domain events |
| Dapper.Contrib | 2.0.78 | Apache-2.0 | |
| dbup-postgresql | 7.0.1 | MIT | Versioned migrations |
| Npgsql | 10.0.4 | PostgreSQL License | Database driver |
| Swashbuckle.AspNetCore | 11.0.1 | MIT | |
| Microsoft.AspNetCore.Authentication.JwtBearer | 10.0.16 | MIT | Validates our own JWT (tech plan decision 8) |
| Microsoft.Bcl.Cryptography | 10.0.16 | MIT | Lifts JwtBearer's transitive 10.0.2 to the patched version (GHSA-jhxf-6qff-p2jg) |

ASP.NET Core Identity core (accounts, password hashing, lockout) ships with the shared framework: no package.
`RankingUp.Infrastructure` references the framework, which also provides the hosting and logging abstractions it uses.

Versions are set in one place, `Directory.Packages.props`.

---

## Database

PostgreSQL only (tech plan decision 10); the schema uses native UUIDs and `TIMESTAMPTZ`.

The schema is built by versioned migrations with DbUp (tech plan decision 9): numbered SQL scripts embedded in
`RankingUp.Infrastructure` under `Persistence/Migrations/Scripts/` (`0001_baseline.sql` is the schema before
migrations). The API binary applies them with `migrate`; each applied script is recorded in the `schemaversions`
table and never runs again. Schema changes go in a new numbered script, never in an applied one. The local demo
data lives in `Persistence/Migrations/Seed/` and runs only with `migrate --seed` in `Development`.
