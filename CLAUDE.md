# Rank Up — API

Platform for organizing matches, competitions and sports communities, connecting players, clubs and events.
Full briefing: `doc/briefing.md` · Current state: `doc/current-state.md` · Build plan: `doc/plan-main-workflow.md` ·
Checklist: `doc/checklist.md` ·
Product decisions: `doc/product-decisions.md` · Tech decisions: `doc/tech-plan.md` · Spec: `doc/spec-main-workflow.md` ·
Future features: `doc/future-feature.md` · Technical backlog: `doc/tech-backlog.md`.

## Language

- Everything in the project is in English: code, comments, docs, commits, PRs.
- Only in-session communication with the user is in Portuguese.
- Existing API messages are still in Portuguese (legacy); translating them changes the contract, so confirm first.

## Product

- **Implemented:** clubs, players, sports (read-only), "ranking" events with a player queue,
  matches with final score, per-event standings (wins/balance), event proximity search, SignalR.
- **Planned:** scoring by each sport's rules, championships with brackets, player ranking
  across competitions, nearby clubs and players, authentication.
- **Sports:** table tennis only at launch (R1); the seed holds only "Table tennis".
- Do not assume unconfirmed requirements: open rules, formats and criteria are listed in `doc/`.
  Flag the question instead of inventing.

## Ongoing remodel

- Incremental evolution: the system runs at every step; do not break API contracts without an explicit decision.
- Keep Dapper + hand-written SQL (PostgreSQL). Do not migrate to EF Core.
- Follow `doc/plan-main-workflow.md` step by step: one small PR per step, each with its own "Done when" checks,
  ticked with evidence in `doc/checklist.md` in the same PR.

## Commands

```bash
dotnet restore RankingUp.sln
dotnet build RankingUp.sln --no-restore          # unused usings/variables fail the build (.editorconfig)
dotnet test RankingUp.sln --no-build --no-restore
dotnet format RankingUp.sln --verify-no-changes   # CI gate; run `dotnet format` to fix
dotnet run --project Source/RankingUp.Api/RankingUp.Api.csproj
docker compose up                                # PostgreSQL 17 + API, seeded
```

Filter tests: `--filter "FullyQualifiedName~<class>"`. Swagger at `/swagger` (not in Production), SignalR at `/api/rankinghub`.

## Architecture

- .NET 10, ASP.NET Core controllers, Dapper, AutoMapper 12 and MediatR 12 (pinned, do not upgrade).
- Clubs, Players and Sports live in `RankingUp.Domain`, `RankingUp.Application` and `RankingUp.Infrastructure`, one folder per context; the Tournament slice (Domain, Application, Data) still has its own projects and moves in at step 2.5.
- Flow: controller → application service → repository interface (Domain) → Dapper repository (Data).
- SQL and Dapper multi-mapping live only in Data projects.
- DI registration in `Setup/DependencyInjection.cs`; mappings in `Setup/AutoMapperConfig.cs`.
- Tournament events: in-memory queue + hosted service + MediatR handlers + SignalR (not durable).

## Conventions

- Entities: integer `Id` + public `UUId`; plural table/entity names.
- Writes depend on `[Table]`, `[Computed]`, `[Write(false)]`, `[OnlyInsert]`, `[OnlyUpdate]`.
- Soft delete: `Disable(userId)` + `DeleteAsync` (performs an update). Reads filter `IsDeleted = FALSE`.
- Multiple writes: existing code uses `TransactionScope` with `TransactionScopeAsyncFlowOption.Enabled`; it is
  replaced by an explicit unit of work in plan step 3.2 (tech plan decision 22). Do not add new uses.
- Do not fix legacy contract names: `UUId`, `GetInicialData`, `Notificacoes`, `ItensPerPage`,
  `TornamentId`, SignalR event `joinned`.

## Configuration

- PostgreSQL only: `DatabaseContext:ConnectionString` via User Secrets or environment variables, never in
  `appsettings*.json`.
- `Scripts/recreate_database.sql` is destructive: do not run it as a check.
- No real authentication: `UserId` comes in the request body.
- Infrastructure details (hosting, network, backups, deploy mechanics) are never written to versioned
  files; they live only in the local, git-ignored `infra/` folder (tech plan decision 24).

More details: `AGENTS.md`.
