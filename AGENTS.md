# Repository Guide

Work follows `doc/plan-main-workflow.md` step by step; each step's checks are ticked with evidence in
`doc/checklist.md` in the same pull request.

## Toolchain and verification

- Use the .NET 10 SDK selected by `global.json` (`10.0.0`, `latestMinor` roll-forward).
- Run solution checks from the repository root in this order:

```bash
dotnet restore RankingUp.sln
dotnet build RankingUp.sln --no-restore
dotnet test RankingUp.sln --no-build --no-restore
```

- `dotnet build` also enforces `.editorconfig`: unused usings and unused variables are build errors.
- Formatting is checked with `dotnet format RankingUp.sln --verify-no-changes`; run `dotnet format RankingUp.sln` to fix.
- CI (`.github/workflows/ci.yml`) runs on every pull request and on `main`: restore with NuGet Audit (high/critical advisories fail), Release build, tests, format check and a `linux/amd64` Docker build. There is no pre-commit hook.
- Run one test project with `dotnet test Test/<Project>/<Project>.csproj`: `RankingUp.Domain.Tests`, `RankingUp.Architecture.Tests` (NetArchTest rules) or `RankingUp.Integration.Tests` (needs Docker: Testcontainers starts PostgreSQL 17 from `Scripts/*.sql`).
- Focus MSTest runs with `--filter "FullyQualifiedName~<namespace-or-class>"`; the clock tests (`Time/`, with a hand-written `FakeTimeProvider`) are in `RankingUp.Domain.Tests`, the `ClubDetailViewModel` validation tests in `RankingUp.Integration.Tests`.

## Runtime configuration

- The API entrypoint is `Source/RankingUp.Api/Program.cs`; run it with `dotnet run --project Source/RankingUp.Api/RankingUp.Api.csproj`.
- Configure `DatabaseContext:ConnectionString` through User Secrets or environment variables, never tracked `appsettings*.json` files. PostgreSQL is the only supported database (`DbFactory` creates Npgsql connections); `Scripts/recreate_database.sql` and `Scripts/seed_local_database.sql` are PostgreSQL scripts.
- `Scripts/recreate_database.sql` is PostgreSQL-specific and destructive; do not run it as a routine setup or verification step.
- Local launch profiles use `http://localhost:5216` and `https://localhost:7056`; Swagger is enabled outside Production and SignalR is mapped at `/api/rankinghub`.
- CORS allows the origins in `Cors:AllowedOrigins` with credentials: `http://localhost:5173` in `appsettings.Development.json`, none in `appsettings.json`.

## Architecture and wiring

- The aggregate slices are Club, Player, Sport, and Tournament; each is split into Domain, Application, and Data projects, with the shared base in `RankingUp.Domain`, `RankingUp.Application` and `RankingUp.Infrastructure` (the slices move into these projects in plan steps 2.2–2.5).
- The practical flow is API controller -> application service -> domain repository interface -> Data repository/raw Dapper SQL. Keep SQL and Dapper multi-mapping in Data projects.
- Register services and repositories in `Source/RankingUp.Api/Setup/DependencyInjection.cs`; register mappings through `Setup/AutoMapperConfig.cs`.
- Tournament domain events use an in-memory singleton queue polled by a hosted service, then MediatR handlers update persistence and publish SignalR messages. This queue is not durable across process restarts.

## Persistence conventions

- Entities generally use an integer `Id` plus public `UUId`; preserve the established spelling and plural entity/table names because mappings and external contracts rely on them.
- Dapper writes depend on attributes such as `[Table]`, `[Computed]`, `[Write(false)]`, `[OnlyInsert]`, and `[OnlyUpdate]`; inspect existing entities before adding persistence fields.
- Deletes are soft deletes: call the entity's `Disable(userId)` and then repository `DeleteAsync`. `DapperRepository.DeleteAsync` intentionally performs an update.
- Normal repository reads must explicitly retain `IsDeleted = FALSE`; there is no global query filter.
- Existing multi-write services use `TransactionScopeAsyncFlowOption.Enabled`; omitting it breaks transactions across `await`. `TransactionScope` is replaced by an explicit unit of work in step 3.2 of `doc/plan-main-workflow.md` (tech plan decision 22), so do not add new uses.
- SQL is written for PostgreSQL (`FALSE`, `LIMIT/OFFSET`, `ON CONFLICT`); compilation alone does not prove it runs, so check new SQL against the compose database.

## Compatibility and change scope

- Treat existing names such as `UUId`, `GetInicialData`, `Notificacoes`, `ItensPerPage`, `TornamentId`, and SignalR event `joinned` as compatibility-sensitive; do not silently correct them.
- User-facing validation and business messages are predominantly Portuguese; match the surrounding contract.
- Do not catch exceptions to return their message. `Setup/GlobalExceptionHandler.cs` turns a `BusinessRuleException` (client-facing rule failure) into 400 with its message and any other exception into 500 with a generic message and no internal details.
- Nullable settings and namespace style are inconsistent across projects. Match the touched project and keep normalization out of unrelated changes.
- Never read `DateTime.Now`/`DateTime.UtcNow`: inject `TimeProvider` (registered as `TimeProvider.System`) and pass the UTC instant into domain methods and events. `DapperRepository` stamps `CreateDate`, `UpdateDate` and `DeleteDate` on insert, update and delete; tests use `FakeTimeProvider`.
- AutoMapper 12.x and MediatR 12.x are deliberately pinned; do not upgrade them incidentally.
- Build the API image from the repository root with `docker build -f Source/RankingUp.Api/Dockerfile -t rankingup-back .`. The image listens on port 8080 and runs as the non-root `app` user (UID 1654). The Dockerfile copies every `.csproj` before restoring so source-only changes reuse the restore layer: a new or moved project must be added to that list. CI publishes `linux/amd64` only.
