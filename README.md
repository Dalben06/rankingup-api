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

1. **Clubs and federations organize.** They create rankings and championships, register
   participants and charge registration fees, either through the platform or offline.
2. **Players join clubs.** A player asks to join and the club approves. A player can belong to
   several clubs, and members can get a member price on registrations.
3. **Matches are scored live.** A referee or the players themselves record each point following
   the official rules (games to 11, win by 2; the organizer picks best of 3, 5 or 7). Points can be
   undone, and both players confirm the final result.
4. **Competitions run in two formats at launch:** groups + knockout, and a **queue ranking**,
   where players enter a queue and play as tables free up. Doubles come later.
5. **Every confirmed match updates the player's rating** (Elo-style), forming one global ranking
   per sport. Friendly matches outside events count too, once both players confirm.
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
| Point-by-point scoring by sport rules | Planned — phase 1 of the remodel |
| Groups + knockout championships | Planned |
| Global player rating | Planned |
| Club approval flow, nearby clubs and players | Planned |
| Payments and club subscriptions | Planned |
| Authentication | Planned (today `UserId` is sent in the request body) |

Still undecided: relationship with federations, rating parameters and anti-manipulation rules,
competition categories (age, gender, level), payment provider, club roles and authentication
provider.

### Project docs

| Document | Content |
|---|---|
| [doc/briefing.md](doc/briefing.md) | Original product briefing |
| [doc/product-decisions.md](doc/product-decisions.md) | Confirmed product decisions |
| [doc/spec-main-workflow.md](doc/spec-main-workflow.md) | MVP behavior spec with acceptance criteria |
| [doc/future-feature.md](doc/future-feature.md) | Features deferred after the MVP |
| [doc/current-state.md](doc/current-state.md) | What the API implements today vs. the briefing |
| [doc/remodel-plan.md](doc/remodel-plan.md) | Remodel phases and the phase 1 design |

---

## Tech Stack

| Layer | Technology |
|---|---|
| Runtime | .NET 10 (ASP.NET Core) |
| API | Minimal Hosting Model, Controllers |
| Real-time | SignalR (`/api/rankinghub`) |
| ORM | Dapper + Dapper.Contrib (raw SQL) |
| Mapping | AutoMapper 12 (MIT) |
| Messaging | MediatR 12 (MIT) |
| Database (local default) | PostgreSQL 17 via Npgsql 10 |
| Database (supported) | MySQL via MySqlConnector 2.5.0, SQL Server via Microsoft.Data.SqlClient |
| API Docs | Swashbuckle / Swagger UI (`/swagger`) |
| Containerisation | Docker (multi-stage, built from repo root) |

---

## Architecture

Clean Architecture with vertical slices per domain aggregate:

```
Source/
├── RankingUp.WebApp.API          # Entry point — controllers, DI wiring, middleware
├── RankingUp.Core                # Cross-cutting — BaseEntity, BaseRepository (Dapper),
│                                 #   DbFactory, IDbStrategy, Settings, MediatR pipeline
├── RankingUp.Background.Service  # Hosted background services
│
├── RankingUp.Club.Domain         # Club aggregate — entities, interfaces
├── RankingUp.Club.Application    # Club use cases, AutoMapper profiles, MediatR handlers
├── RankingUp.Club.Data           # Club Dapper repositories
│
├── RankingUp.Player.Domain
├── RankingUp.Player.Application
├── RankingUp.Player.Data
│
├── RankingUp.Sport.Domain
├── RankingUp.Sport.Application
├── RankingUp.Sport.Data
│
├── RankingUp.Tournament.Domain
├── RankingUp.Tournament.Application  # Includes SignalR hub notifications
└── RankingUp.Tournament.Data

Test/
└── RankingUp.Club.Application.Tests
    └── ViewModels
```

The data layer uses a **Strategy + Factory pattern** (`DbFactory` → `IDbStrategy`) to select the
database driver at runtime based on `appsettings.json DatabaseContext.DatabaseType`.

Soft-delete is implemented via an `IsDeleted` flag — `DeleteAsync<T>` intentionally calls
`CoreUpdateAsync` rather than a physical DELETE.

---

## Prerequisites

- [Docker](https://docs.docker.com/get-docker/) with Compose (recommended path)
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) for local builds and tests

---

## Running Locally

### 1. Start the Docker stack (recommended)

The repository ships a PostgreSQL 17 + API Compose stack. It creates the schema, loads
reference/demo data on first start, and exposes the API on port `8080`.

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

Demo data includes two sports, one club, and two players. Run the end-to-end smoke check:

```bash
./Scripts/smoke_local.sh
```

Reset the database and reseed from scratch (destroys local data):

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
cd Source/RankingUp.WebApp.API
dotnet user-secrets set "DatabaseContext:ConnectionString" "Host=localhost;Port=5432;Database=rankingup;Username=rankingup;Password=your_password"
```

`DatabaseContext:DatabaseType` values are `1` MySQL, `2` SQL Server, and `3` PostgreSQL. Local
development defaults to `3`; the schema and seed scripts are PostgreSQL-specific.

```bash
dotnet restore
dotnet run --project Source/RankingUp.WebApp.API
```

The API will be available at:

- HTTP: `http://localhost:5216`
- HTTPS: `https://localhost:7056`
- Swagger UI: `https://localhost:7056/swagger`
- SignalR Hub: `https://localhost:7056/api/rankinghub`

CORS is configured to allow `http://localhost:5173` (Vite frontend dev server).

---

## Running Tests

```bash
dotnet test Test/RankingUp.Club.Application.Tests/RankingUp.Club.Application.Tests.csproj
```

The test project covers the Club application ViewModel validation rules. There is no configured
lint, formatter, or codegen step; `dotnet build` is the type-check.

---

## Open-Source Dependencies

All runtime dependencies are open-source with permissive licenses.

| Package | Version | License | Notes |
|---|---|---|---|
| AutoMapper | 12.0.1 | MIT | Pinned to 12.x — 13+ requires commercial license |
| AutoMapper.Extensions.Microsoft.DependencyInjection | 12.0.0 | MIT | Pinned to 12.x |
| MediatR | 12.0.1 | Apache-2.0 | Pinned to 12.x — 13+ requires commercial license |
| Dapper.Contrib | 2.0.78 | Apache-2.0 | |
| MySqlConnector | 2.5.0 | MIT | Replaces GPL-2.0 `MySql.Data` |
| Npgsql | 10.0.2 | PostgreSQL License | Local/default provider |
| Microsoft.Data.SqlClient | 7.0.0 | MIT | Replaces deprecated/vulnerable `System.Data.SqlClient` |
| Swashbuckle.AspNetCore | 10.1.7 | MIT | |
| Microsoft.Extensions.Hosting.Abstractions | 10.0.0 | MIT | |

---

## Database Providers

`DbFactory` selects the driver from `DatabaseContext.DatabaseType`:

- `1` — MySQL
- `2` — SQL Server
- `3` — PostgreSQL (local default)

`Scripts/recreate_database.sql` and `Scripts/seed_local_database.sql` are PostgreSQL-specific.
PostgreSQL uses native UUIDs and `TIMESTAMPTZ`, so the Dapper `Guid` handler used for MySQL must
stay out of the PostgreSQL path.
