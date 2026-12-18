# Rank Up — Build Checklist

Tracks every check of the [build plan](plan-main-workflow.md) and every acceptance criterion of the
[main workflow spec](spec-main-workflow.md). It is the single place to see what is done and how it was
verified.

## How to use

- Tick an item (`- [x]`) only after its check actually ran and passed, in the same pull request that
  made it pass.
- Under a ticked item, add one evidence line: the command or test that proved it, its result, the date
  and the pull request. Example: `Evidence: dotnet build → 0 errors; git status clean (2026-12-17, #14)`.
- An item that can only be checked later (e.g. after merge) stays unticked with a `Pending:` line saying
  when and how to check it.
- Spec items are ticked when the named test exists and is green in CI. Test names carry the rule
  (`R21_FirstWaitingPlayerFacesNextOne`), so `grep -rhoE 'R[0-9]+a?_' Test | sort -u` finds them.

## Definition of done for every step

Every step below also needs:
1. The pull request's CI is green (from step 0.4 on).
2. The step's own **Done when** checks pass.
3. Until step 3.4c, `./Scripts/smoke_local.sh` against `docker compose up` still passes. From 3.4c on,
   the journeys replace it.

---

## Phase 0 — Safety net first

### 0.0 Record the decisions taken while planning
- [x] Every row of "Decisions taken while planning" is findable in `product-decisions.md`,
  `spec-main-workflow.md` or `tech-plan.md`.
  Evidence: one grep per row; 17 of 19 rows were recorded by #13; "Geocoding (R9)" and "Feature order"
  were only in the plan and became tech-plan decisions 25 and 26 (2026-12-17, #14).
- [x] Nothing in those docs contradicts the plan; `CLAUDE.md`, `AGENTS.md` and `README.md` point to the
  plan and stop recommending `TransactionScope`.
  Evidence: read through the docs (#13); `CLAUDE.md`/`AGENTS.md` mention `TransactionScope` only as
  "do not add new uses" (2026-12-17, #14).

### 0.1 Fix `.gitignore`
- [x] After `dotnet build RankingUp.sln -c Release`, `git status` shows nothing new.
  Evidence: build 0 errors; `git status --porcelain` lists only this PR's edits; 18/18 tests pass;
  `docker compose up --build --wait` healthy and `smoke_local.sh` → "smoke OK" (2026-12-17, #14).

### 0.2 `Directory.Build.props` + `Directory.Packages.props`
- [x] `grep -rn 'Version=' Source Test --include=*.csproj` returns nothing.
  Evidence: grep exit 1 (no match) (2026-12-17, #15).
- [x] `dotnet list package` shows the same versions as before.
  Evidence: `dotnet list package --include-transitive` before/after the props, 493 lines, identical. The
  only change is the separate, owner-approved update of Swashbuckle.AspNetCore 10.1.7 → 10.3.1, which
  fixes Microsoft.OpenApi 2.4.1 (GHSA-v5pm-xwqc-g5wc, high) (2026-12-17, #15).
- [x] NuGet Audit turns high/critical advisories (`NU1903`, `NU1904`) into restore errors.
  Evidence: removing one suppression makes `dotnet restore` fail with `error NU1903`. Suppressed until
  the step that removes the package: Pkcs via Microsoft.Data.SqlClient (1.6), AutoMapper (2.5) (2026-12-17, #15).
- [x] Build and tests pass.
  Evidence: Release build 0 errors; 18/18 tests; `docker compose up --build --wait` healthy, smoke OK,
  `/swagger/v1/swagger.json` 200 (2026-12-17, #15).

### 0.3 Strict `.editorconfig`
- [x] Build passes.
  Evidence: Release build 0 warnings, 0 errors; 18/18 tests; `docker compose up --build --wait` healthy,
  smoke OK (2026-12-17, #16).
- [x] Adding an unused `using` to any file breaks `dotnet build`.
  Evidence: `using System.Text;` added to `RankingUp.Core/Domain/BaseEntity.cs` → `error IDE0005`; file
  restored (2026-12-17, #16).
- [x] `dotnet format --verify-no-changes` exits 0.
  Evidence: `dotnet format RankingUp.sln --verify-no-changes` → exit 0 (2026-12-17, #16).

### 0.4 CI workflow (GitHub Actions)
- [x] The pull request shows a green check (restore, Release build, tests, format, NuGet Audit,
  `linux/amd64` Docker build).
  Evidence: run 49997198780, both jobs green (2026-12-17, #17).
- [x] A throwaway branch with a failing test shows red.
  Evidence: draft PR #18 with `Throwaway_CiMustTurnRed` → "Build, test and format" failed (run
  49997433605); PR closed and branch deleted (2026-12-17, #17).
- [x] The Actions run takes a few minutes, not tens.
  Evidence: jobs run in parallel; build/test/format 54 s, Docker 1 min 4 s (2026-12-17, #17).

### 0.5 Dependabot
- [x] GitHub → Insights → Dependency graph → Dependabot lists NuGet, GitHub Actions and Docker.
  Evidence: after `.github/dependabot.yml` reached `main` (#22), Dependabot's config check passed and it
  ran all three: NuGet and Docker opened PRs; GitHub Actions opened none because every action is already
  on its latest major (2026-12-17, #22, #25).
- [x] The first run opens at most one grouped pull request per ecosystem.
  Evidence: NuGet → one grouped minor/patch PR (#25, 9 packages, CI green, smoke OK, merged). Majors came
  one by one and wait for the owner: Docker `dotnet/sdk` and `dotnet/aspnet` 10.0 → 11.0 (#23, #24),
  `coverlet.collector` 8 → 10 (#26) (2026-12-17, #22, #25).
---

## Phase 1 — Clean up the running system

### 1.1 Global exception handler
- [x] `grep -rn 'ex.Message' Source` is empty.
  Evidence: grep exit 1 (no match); 69 `catch (Exception` became 2 (hosted queue loop, health check);
  Release build 0 warnings, 18/18 tests, format exit 0 (2026-12-17, #35).
- [x] With the database container stopped, `curl -i localhost:8080/api/Club/GetAll` returns 500 with no
  stack trace or SQL text.
  Evidence: `docker compose stop postgres` → `HTTP/1.1 500`, body
  `{"success":false,"errors":["Ocorreu um erro inesperado."]}`, the exception only in the API log. A business
  rule keeps its contract: `DELETE /api/Club/DisableClub/<unknown>` → 400 `["Clube não encontrado!"]`
  (2026-12-17, #35).
- [x] Smoke passes.
  Evidence: `docker compose up --build --wait` healthy; `smoke_local.sh` → "smoke OK", again after
  restarting postgres (2026-12-17, #35).

### 1.2 Dockerfile
- [x] `docker compose up --build` is healthy.
  Evidence: `docker compose up --build --wait` → postgres and api Healthy; `smoke_local.sh` → "smoke OK"
  (2026-12-17, #36).
- [x] `docker compose exec api id -u` is not 0.
  Evidence: prints `1654` (the image's `app` user) (2026-12-17, #36).
- [x] `docker buildx build --platform linux/amd64 -f Source/RankingUp.WebApp.API/Dockerfile .` succeeds.
  Evidence: exit 0 on an arm64 Mac (emulated) (2026-12-17, #36).
- [x] A second build with only a `.cs` change skips the restore layer.
  Evidence: after appending a comment to `RankingUp.Core/Domain/BaseEntity.cs`, `--progress=plain` shows
  `[build 19/20] RUN dotnet restore … CACHED` while `COPY Source/` and `dotnet publish` ran again; file
  restored (2026-12-17, #36).

### 1.3 CORS and Swagger from configuration
- [x] With `ASPNETCORE_ENVIRONMENT=Production`, `/swagger` returns 404.
  Evidence: `docker compose run -e ASPNETCORE_ENVIRONMENT=Production api` (log "Hosting environment:
  Production") → `/swagger`, `/swagger/index.html`, `/swagger/v1/swagger.json` all 404; in Development
  `/swagger/index.html` → 200 (2026-12-17, #37).
- [x] A request with `Origin: http://evil.example` gets no `Access-Control-Allow-Origin` header.
  Evidence: in Production and in Development, `GET /api/Sport/GetAll` (200) and the `OPTIONS` preflight to
  `/api/Club/CreateClub` (204) carry no `Access-Control-*` header; in Development `Origin:
  http://localhost:5173` still gets `Access-Control-Allow-Origin: http://localhost:5173`. Build 0 warnings,
  18/18 tests, format exit 0, `docker compose up --build --wait` healthy, smoke OK (2026-12-17, #37).

### 1.4 `TimeProvider` and UTC
- [x] `grep -rn 'DateTime.Now\|DateTime.UtcNow' Source` is empty.
  Evidence: grep exit 1 (no match). `TimeProvider.System` is injected; `BaseRepository` stamps the audit dates,
  `StartEvent`/`FinishEvent` and event timestamps take the caller's UTC instant; `TournamentClockTests` use a
  hand-written `FakeTimeProvider`. Release build 0 warnings, 20/20 tests, format exit 0 (2026-12-17, #38).
- [x] Smoke passes.
  Evidence: `docker compose up --build --wait` healthy; `smoke_local.sh` → "smoke OK"; the rows it wrote hold
  `+00` dates matching the database's UTC clock (queue `CreateDate`/`UpdateDate`/`DeleteDate`, ranking
  `StartDate`/`FinishDate`); `GET /api/Ranking/GetGames/<id>` returns `createDate` `…+00:00` as before
  (2026-12-17, #38).

### 1.5 Table tennis only (R1)
- [x] `GET /api/Sport/GetAll` returns exactly one sport, "Table tennis".
  Evidence: after `docker compose down -v && docker compose up --build --wait`, `GET /api/Sport/GetAll` →
  `{"success":true,"data":[{"name":"Table tennis",…,"uuId":"bec6d441-…"}]}`; `smoke_local.sh` now asserts
  exactly one sport named "Table tennis" → "sports=1 (Table tennis)", "smoke OK"; `Magic` gone from the seed
  and `ECategory`; build 0 warnings, 18/18 tests, format exit 0 (2026-12-17, #39).

### 1.6 PostgreSQL only
- [x] `MySqlConnector` and `Microsoft.Data.SqlClient` are gone from `Directory.Packages.props`.
  Evidence: grep exit 1 on `Directory.Packages.props`; `dotnet list package --include-transitive` has no
  MySql, SqlClient or Pkcs entry; restore with NuGet Audit passes (2026-12-17, #40).
- [x] The `NuGetAuditSuppress` for GHSA-846f-f764-76mx is removed from `Directory.Build.props` and
  restore still passes.
  Evidence: done early: Microsoft.Data.SqlClient 7.1.2 (#25) brings a fixed Pkcs, so the suppression
  was dropped; restore with audit passes (2026-12-17).
- [x] The API starts with only `DatabaseContext:ConnectionString`.
  Evidence: `DatabaseType` removed from `Settings`, `appsettings.json` and `compose.yaml`; the strategies and
  `DbFactory`'s switch are gone. In the compose container `printenv` lists only
  `DatabaseContext__ConnectionString`, and the API is Healthy (2026-12-17, #40).
- [x] Smoke passes.
  Evidence: `docker compose down -v && docker compose up --build --wait` healthy, `smoke_local.sh` → "smoke
  OK"; Release build 0 warnings, 18/18 tests, format exit 0 (2026-12-17, #40).

---

## Phase 2 — Four projects with a well-structured domain

### 2.1 Skeleton
- [x] `dotnet test` runs `RankingUp.Domain.Tests`, `RankingUp.Architecture.Tests` and
  `RankingUp.Integration.Tests`, including one integration test that reads the seeded sport from a
  Testcontainers database.
  Evidence: `dotnet test RankingUp.sln -c Release` → Domain.Tests 2/2, Architecture.Tests 4/4,
  Integration.Tests 19/19; `SeededDatabaseTests.Seeded_sport_is_table_tennis` reads "Table tennis" through
  `DbFactory` → `DapperRepository` → `SportsRepository` from `postgres:17-alpine` built by `Scripts/*.sql`
  (~5 s, 4 runs in a row). Release build 0 warnings, format exit 0 (2026-12-17, #43).
- [x] An architecture test fails if a `using RankingUp.Infrastructure` is added to a Domain file.
  Evidence: a Domain → Infrastructure project reference is a cycle and does not build, so the proof used a
  temporary binary reference to the built `RankingUp.Infrastructure.dll` and a Domain file with
  `using RankingUp.Infrastructure.Persistence;` and `typeof(DbFactory)` →
  `Domain_depends_on_no_other_project` failed with "Failing types: RankingUp.Domain.Common.ArchitectureProbe"
  (1 failed, 3 passed); reverted → 4/4 (2026-12-17, #43).
- [x] Smoke passes.
  Evidence: `docker compose down -v && docker compose up --build --wait` healthy, `smoke_local.sh` → "smoke
  OK". Contract: `/swagger/v1/swagger.json` (`jq -S`) differs from `main` only in `info.title`
  ("RankingUp.WebApp.API" → "RankingUp.Api", accepted by the owner); with PostgreSQL stopped
  `GET /api/Sport/GetAll` → 500 `{"success":false,"errors":["Ocorreu um erro inesperado."]}`, identical to
  `main`; `DELETE /api/Club/DisableClub/<unknown uuid>` → 400 "Clube não encontrado!", identical to `main`;
  `id -u` in the API container → 1654; `docker buildx build --platform linux/amd64` exit 0, image
  `amd64` with entrypoint `RankingUp.Api.dll` (2026-12-17, #43).

### 2.2 Move Sports
- [x] The old Sport projects are gone from `RankingUp.sln`.
  Evidence: `grep -c "RankingUp.Sport\." RankingUp.sln` → 0; `Source/RankingUp.Sport.*` deleted; code now in
  `RankingUp.Domain/Sports`, `RankingUp.Application/Sports` and `RankingUp.Infrastructure/Persistence/Sports`
  (2026-12-17, #44).
- [x] `grep -rn AutoMapper` in the Sports context is empty.
  Evidence: `grep -rn AutoMapper Source/*/Sports Source/*/Persistence/Sports` → exit 1 (no match); mapping in
  `Application/Sports/Mappings/SportMappings.cs` (2026-12-17, #44).
- [x] Zero nullable warnings in the moved code.
  Evidence: `dotnet build RankingUp.sln --no-incremental` → 0 warnings, 0 errors; `dotnet format
  --verify-no-changes` exit 0; `dotnet test` → Domain.Tests 2/2, Architecture.Tests 4/4,
  Integration.Tests 19/19 (2026-12-17, #44).
- [x] Smoke passes with identical responses (JSON diff before/after).
  Evidence: on a fresh `docker compose down -v && up --build --wait`, `main` and this branch return identical
  JSON and status codes (`diff -r` empty) for `swagger.json` and 20 calls: `Sport/GetAll`, `GetSportById`
  (seeded and unknown), `Club/GetInicialData`, `GetAll`, `GetClub`, `GetClubsBySport`, `CreateClub` with
  a sport, `Club/AddSport` (unknown, duplicate), `Player/GetAll`, `GetPlayer`, `GetPlayersFromClub`,
  `CreatePlayer` with a sport, `Player/AddSport` (unknown, duplicate); generated UUIDs normalized.
  `smoke_local.sh` → "smoke OK", same output apart from the generated ids (2026-12-17, #44).

### 2.3 Move Clubs
- [x] The old Club projects are gone from `RankingUp.sln`.
  Evidence: `grep -c "RankingUp.Club" RankingUp.sln` → 0; `dotnet sln list` → 11 source + 3 test projects;
  `Source/RankingUp.Club.*` deleted; code now in `RankingUp.Domain/Clubs`, `RankingUp.Application/Clubs` and
  `RankingUp.Infrastructure/Persistence/Clubs`; entity `Clubs` renamed `Club` with `[Table("Clubs")]`;
  unused `ECategory` deleted (2026-12-17, #45).
- [x] `grep -rn AutoMapper` in the Clubs context is empty.
  Evidence: `grep -rn AutoMapper Source/RankingUp.Domain/Clubs Source/RankingUp.Application/Clubs
  Source/RankingUp.Infrastructure/Persistence/Clubs` → no match; mapping in
  `Application/Clubs/Mappings/ClubMappings.cs`; the Player profile bridges `Club → ClubViewModel` through
  `ToViewModel()` until 2.4 (2026-12-17, #45).
- [x] Zero nullable warnings in the moved code.
  Evidence: `dotnet build RankingUp.sln --no-incremental` → 0 warnings, 0 errors; `dotnet format
  --verify-no-changes` exit 0; `dotnet test` → Domain.Tests 2/2, Architecture.Tests 4/4,
  Integration.Tests 19/19 (2026-12-17, #45).
- [x] Smoke passes with identical responses (JSON diff before/after).
  Evidence: on a fresh `docker compose down -v && up --build --wait`, `main` and this branch return identical
  JSON and status codes (`diff -r` empty) for `swagger.json` and 48 calls: club reads (`GetInicialData`,
  `GetAll`, `GetClub`, `GetClubsBySport`, seeded and unknown), `CreateClub` (full with a sport, minimal with
  null optional fields, no `uuId`, invalid), `UpdateClub` (full, optional fields to null, unknown, invalid),
  `Club/AddSport` (new, duplicate, unknown sport, unknown club), `RemoveSport` (existing, unknown),
  `DisableClub` (existing, unknown), `CreatePlayer` with a club, `Player/AddClub` (new, duplicate, unknown),
  player reads by club, `CreateRanking` with a club (and unknown club), `GetRankingsByClub`; generated UUIDs
  normalized; two runs on `main` are identical. `smoke_local.sh` → "smoke OK". Accepted change:
  `CreateClub` without `sportsUUId` now creates the club (200) and `"sportsUUId": null` returns a 400
  validation error; both returned 500 on `main` (2026-12-17, #45).

### 2.4 Move Players
- [x] The old Player projects are gone from `RankingUp.sln`.
  Evidence: `grep -c "RankingUp.Player" RankingUp.sln` → 0; `dotnet sln list` → 8 source + 3 test projects;
  `Source/RankingUp.Player.*` deleted; code now in `RankingUp.Domain/Players`, `RankingUp.Application/Players` and
  `RankingUp.Infrastructure/Persistence/Players`; entities `Players`, `PlayerClubs`, `PlayerSports` renamed `Player`,
  `PlayerClub`, `PlayerSport` with their `[Table]` names kept (2026-12-17, #46).
- [x] `grep -rn AutoMapper` in the Players context is empty.
  Evidence: `grep -rn AutoMapper Source/*/Players Source/*/Persistence/Players` → exit 1 (no match); mapping in
  `Application/Players/Mappings/PlayerMappings.cs`; `AutoMapperConfig` registers only the Tournament profile
  (2026-12-17, #46).
- [x] Zero nullable warnings in the moved code.
  Evidence: `dotnet build RankingUp.sln -c Release --no-incremental` → 0 warnings, 0 errors; `dotnet format
  --verify-no-changes` exit 0; `dotnet test` → Domain.Tests 2/2, Architecture.Tests 4/4, Integration.Tests 19/19
  (2026-12-17, #46).
- [x] Smoke passes with identical responses (JSON diff before/after).
  Evidence: on a fresh `docker compose down -v && up --build --wait`, `main` and this branch return identical JSON
  and status codes (`diff -r` empty) for `swagger.json` and 50 calls: `Player/GetAll`, `GetPlayer` (seeded,
  unknown, created), `GetPlayersFromClub` (seeded, unknown), `CreatePlayer` (with club, explicit `uuId` + sport,
  minimal, no name, long description, null phone, unknown club/sport, duplicate `uuId` → 500 on both),
  `UpdatePlayer` (full, with club/sport lists, empty lists, unknown, invalid), `AddSport`/`AddClub` (new,
  duplicate, unknown sport/club, unknown player), `RemoveSport`/`RemoveClub` (existing, again, unknown),
  `Ranking/CreateRanking`, `AddPlayer` (new, duplicate), `AddPlayerQuickly` (existing phone, new, no name, no
  phone), ranking players and queue; generated UUIDs, dates and trace ids normalized; two runs on `main` are
  identical. `smoke_local.sh` → "smoke OK"; `id -u` in the API container → 1654; `docker buildx build --platform
  linux/amd64` exit 0 (2026-12-17, #46).

### 2.5 Move Tournament as Sessions + Matches
- [x] The old Tournament projects and `RankingUp.Background.Service` are gone from `RankingUp.sln`.
  Evidence: `grep -c "Tournament\|Background" RankingUp.sln` → 0; `Source/RankingUp.Tournament.*` and
  `Source/RankingUp.Background.Service` deleted. Code now in `Domain/Sessions`, `Domain/Matches`, `Application/Sessions`,
  `Application/Matches`, `Infrastructure/Persistence/Sessions`, `Infrastructure/Persistence/Matches`; the event queue
  (`QueueTaskEvent`, no longer a static singleton) and its hosted service in `Infrastructure/Messaging`, reached by the
  application services through `IEventQueue` (`Application/Common/Messaging`), registered as one singleton for both;
  `QueueTaskEventTests` check its order; `RankingHub` in `Api/Hubs`, reached from the handler through
  `ISessionLiveUpdates` (new rule `Application_does_not_depend_on_aspnetcore` fails on a probe type using SignalR, then
  passes once removed). Renamed with `[Table]` kept: `Tournaments` → `RankingSession`, `TournamentTeam` →
  `SessionParticipant` (`TournamentTeams`), `RankingQueue` → `SessionQueueEntry` (`RankingQueues`), `TournamentGame` →
  `Match` (`TournamentGames`), `RankingTeam` → `SessionStanding`, `RankingTeamDomainService` →
  `SessionStandingsService`, and their repositories; application services, view models, `TournamentFilter`,
  `RankingUpdateSignalr` and `SignalrRankingEventType` keep their names (2026-12-17, #47).
- [x] `grep -rn AutoMapper` in the Sessions and Matches contexts is empty.
  Evidence: `grep -rn AutoMapper Source` → exit 1 (no match); mapping in `Application/Sessions/Mappings/SessionMappings.cs`
  and `Application/Matches/Mappings/MatchMappings.cs`; `Setup/AutoMapperConfig.cs` deleted (2026-12-17, #47).
- [x] Zero nullable warnings in the moved code.
  Evidence: `dotnet build RankingUp.sln -c Release --no-incremental` → 0 warnings, 0 errors; `dotnet format
  --verify-no-changes` exit 0; `dotnet test` → Domain.Tests 2/2, Architecture.Tests 5/5, Integration.Tests 21/21
  (2026-12-17, #47).
- [x] Smoke passes with identical responses (JSON diff before/after).
  Evidence: on a fresh `docker compose down -v && up --build --wait`, `main` and this branch return identical JSON and
  status codes (`diff -r` empty) for `swagger.json` and 88 calls covering every `/api/Ranking` and `/api/RankingHub` route:
  reads on empty and unknown ids, `CreateRanking` (club info, own info, invalid, missing address, unknown club),
  `GetByFilter` (distance, dates, pages, finished), `UpdateRanking` (hours unchanged, own info, unknown, invalid),
  `StartRanking`/`FinishRanking`, `AddPlayer`/`AddPlayerQuickly`/`RemovePlayer` (new, duplicate, unknown, playing),
  `CreateGame`/`CreateGameUsingQueue` (limits, same team, unknown), `UpdateGame` (partial, tie, final, unknown), standings,
  `Delete`, `Notify`, on a manual and an automatic-queue ranking. The 21 SignalR messages received by a long-polling client
  joined to each ranking (`joinned`, and `rankingUpdate` with `PlayerAdded`, `PlayerRemoved`, `GameCreated`, `GameUpdated`,
  `GameFinished`, `RankingTable`, `RankingStarted`, `RankingFinished`) are identical too. UUIDs, today's timestamps and
  trace ids normalized; two runs on `main` are identical. `smoke_local.sh` → "smoke OK"; `id -u` in the API container →
  1654; `docker buildx build --platform linux/amd64` exit 0, image `amd64` with entrypoint `RankingUp.Api.dll`
  (2026-12-17, #47).
- [x] `RankingUp.sln` has 4 source projects + 3 test projects.
  Evidence: `dotnet sln list` → `RankingUp.Api`, `RankingUp.Application`, `RankingUp.Domain`, `RankingUp.Infrastructure`,
  `RankingUp.Architecture.Tests`, `RankingUp.Domain.Tests`, `RankingUp.Integration.Tests` (2026-12-17, #47).
- [x] No AutoMapper package remains.
  Evidence: both `AutoMapper` entries gone from `Directory.Packages.props`; `dotnet list RankingUp.sln package
  --include-transitive | grep -ci automapper` → 0; its Dependabot `ignore` entry removed (2026-12-17, #47).
- [x] The three AutoMapper `NuGetAuditSuppress` entries are removed from `Directory.Build.props` and
  restore still passes.
  Evidence: `grep -c NuGetAuditSuppress Directory.Build.props` → 0; `dotnet restore RankingUp.sln --force` with NuGet
  Audit passes (2026-12-17, #47).

### 2.6 Docs after the consolidation
- [x] Every path and command in `CLAUDE.md`, `AGENTS.md`, `README.md` and `current-state.md` exists and
  runs.
  Evidence: a script checked the 182 backtick references and every relative link of the four files: every path exists
  (short forms such as `Infrastructure/Messaging` and `Application/<Context>/Mappings` resolved under `Source/`) and every
  type, setting and attribute name is in the code; `[Authorize]` is cited as absent. Commands run: `dotnet restore`
  (solution and root), `dotnet build --no-restore` (0 warnings), `dotnet test` (solution, each project, `--filter`),
  `dotnet format --verify-no-changes` (exit 0), `docker compose down --volumes` and `up --build --detach --wait`
  (healthy; `/health/ready`, `/health/live`, `/swagger`, hub negotiate → 200), `smoke_local.sh` → "smoke OK",
  `docker build -f Source/RankingUp.Api/Dockerfile -t rankingup-back .` (exit 0), `id -u` → 1654, and `dotnet run
  --project` (both forms) against the compose database → listening on `https://localhost:7056` and
  `http://localhost:5216`, health, Swagger and hub 200. Not run, so as not to touch the local setup: `cp .env.example .env`
  (`.env.example` has every key `compose.yaml` uses) and `dotnet user-secrets set` (`user-secrets list` works, the API
  has a `UserSecretsId`). Fixed on the way: README test section and package versions, AGENTS test list and nullable
  note, `current-state.md` names, code layout and the false "Swagger declares JWT". `Nullable` is now on once in
  `Directory.Build.props` instead of in each project; Release build 0 warnings, tests 2/5/21 (2026-12-17, #48).

---

## Phase 3 — Foundations for the features

### 3.1 Versioned migrations with DbUp
- [x] `docker compose down -v && docker compose up --build --wait` is healthy and `schemaversions`
  lists `0001`.
  Evidence: `docker compose -p rankingup-phase3 down -v && … up --build --wait` → exit 0; `migrate` exited 0, `postgres`
  and `api` healthy, `/health/ready` and `/swagger` 200; `SELECT scriptname FROM schemaversions` →
  `…Migrations.Scripts.0001_baseline.sql`, `…Migrations.Seed.0001_demo_data.sql` (2026-12-17, #50).
- [x] Running `migrate` again changes nothing.
  Evidence: after smoke, `pg_dump` hash identical before and after `docker compose run --rm migrate` (`migrate --seed`),
  `… run --rm migrate migrate` and `dotnet run --project Source/RankingUp.Api/RankingUp.Api.csproj -- migrate --seed`
  ("0 script(s) applied", exit 0); `--seed` with `ASPNETCORE_ENVIRONMENT=Production` → exit 1, nothing written.
  `SeededDatabaseTests.Running_migrate_again_changes_nothing` green (2026-12-17, #50).
- [x] Integration tests create their database through the same migrations.
  Evidence: `SeededDatabaseTests` starts a plain `postgres:17-alpine` and runs `DatabaseMigrator.Migrate(seed: true)`;
  `Migrations_are_recorded_in_schemaversions` and `Seeded_sport_is_table_tennis` green; `MigrateCommandTests` cover
  the `--seed` refusal outside Development. `dotnet test RankingUp.sln -c Release --no-build` → 2/5/30
  (2026-12-17, #50).
- [x] Smoke passes.
  Evidence: `./Scripts/smoke_local.sh` against the fresh compose → "smoke OK"; Release build 0 warnings, `dotnet format
  --verify-no-changes` exit 0 (2026-12-17, #50).

### 3.2 Unit of work
- [x] `grep -rn TransactionScope Source` is empty.
  Evidence: `grep -rn TransactionScope Source` → no output, exit 1; the 24 blocks became `BeginTransactionAsync()` /
  `CommitAsync()` on the request-scoped `IUnitOfWork` (2026-12-17, #51).
- [x] An integration test shows a use case that fails halfway leaves no row written.
  Evidence: `UnitOfWorkTests.CreateClub_that_fails_halfway_leaves_no_row_written` (club and its sport written, then a
  failure) → 0 `Clubs` and 0 `ClubSports` rows; `CreateClub_commits_the_club_and_its_sport` → 1 and 1. With the
  transaction disabled the first test fails (0 expected, 1 found). `dotnet test RankingUp.sln -c Release --no-build`
  → 2/5/32 (2026-12-17, #51).
- [x] Smoke passes.
  Evidence: `docker compose -p rankingup-phase3 down -v && … up --build --wait` → exit 0, `api` and `postgres` healthy;
  `./Scripts/smoke_local.sh` → "smoke OK"; by hand: an `autoQueue` session created a match on its own after the
  second player joined and again after the first match finished, club create (with sport) → player create (with
  club) → club disable all succeeded, no errors in the API log. Release build 0 warnings, `dotnet format
  --verify-no-changes` exit 0 (2026-12-17, #51).

### 3.3 Domain base and in-process domain events
- [x] `grep -rn QueueTaskEvent Source` is empty.
  Evidence: `grep -rn QueueTaskEvent Source` → no output, exit 1; `QueueTaskEvent`, `QueueHostedTaskService`,
  `RunEventTaskService` and `IEventQueue` are deleted, and services publish the aggregates' events through
  `IMediatorHandler.PublishDomainEvents` after `CommitAsync()` (2026-12-17, #52).
- [x] An integration test shows a rolled-back use case publishes no event.
  Evidence: `DomainEventDispatchTests.AddPlayer_that_rolls_back_publishes_no_event` (participant and queue entry
  written, then a failure) → 0 `TournamentTeams` and 0 `RankingQueues` rows, no live update sent; the committed control
  test → 1, 1 and one `PlayerAdded`; a live-update handler that fails after the commit is logged and the request still
  succeeds. Publishing before the commit makes the rollback test fail (collection not empty). `dotnet test
  RankingUp.sln -c Release --no-build` → 2/5/33 (2026-12-17, #52).
- [x] Smoke passes without its polling loop.
  Evidence: `docker compose -p rankingup-phase3 down -v && … up --build --wait` → exit 0, `api` and `postgres` healthy;
  `./Scripts/smoke_local.sh` (queue read once, right after the two `AddPlayer` calls, expected 2) → "smoke OK"; by
  hand: an `autoQueue` session has its match as soon as the second `AddPlayer` returns, and after it finishes the next
  one is created with the queue empty again; starting an `autoQueue` session with two queued players creates one match;
  removing a queued player empties the queue; errors are still the Portuguese texts; no errors in the API log. Release
  build 0 warnings, `dotnet format --verify-no-changes` exit 0 (2026-12-17, #52).

### 3.4a Accounts, sign-in and JWT (journey "Sign up")
- [x] Sign up Ana with `ana@example.com` → 201 with Ana's player profile.
  Evidence: `SignUpJourneyTests.R2_SignUp_gives_an_account_and_its_player_profile_together` → 201, `Location: /api/me`,
  `data.player.name` "Ana"; against the fresh compose `POST /api/accounts` → 201 with Ana's player; a short password and
  the same email again create no player (`R2_A_password_shorter_…`, `R2_The_same_email_…`). `dotnet test RankingUp.sln
  -c Release --no-build` → 2/5/42 (2026-12-17, #55).
- [x] Sign in → JWT that expires in 7 days; `GET /api/me` → Ana's profile, a single player.
  Evidence: the same journey decodes the token: HS256, issuer `rankingup-api`, audience `rankingup-app`, `exp − iat` =
  7 days, subject = the account's `UUId`; `GET /api/me` → one `player` object, the one created at sign-up; without a
  token or with a token signed by another key → 401. Against compose: `exp − iat` = 7.0 days, `/api/me` → Ana, no token
  → 401 (2026-12-17, #55).
- [x] 5 wrong passwords in a row → sign-in blocked, even with the right password, until the lockout
  ends.
  Evidence: `R2_Five_wrong_passwords_in_a_row_block_sign_in_until_the_lockout_ends` → the 5th and then the right password
  get the locked-out error, `LockoutEnd` ≈ now + 15 min, and after it passes sign-in → 200; `R2_Four_wrong_passwords_…`
  → still allowed. With `MaxFailedAccessAttempts = 6` the lockout test fails. Against compose: same results, 14:59 left,
  200 after the lockout end (2026-12-17, #55).
- [x] Smoke passes.
  Evidence: `docker compose -p rankingup-phase3 down -v && … up --build --wait` → exit 0, `api` and `postgres` healthy,
  `schemaversions` lists `0002_users.sql`; `./Scripts/smoke_local.sh` → "smoke OK"; no errors in the API log; `dotnet
  restore` (NuGet Audit, `Microsoft.Bcl.Cryptography` pinned to 10.0.16) OK, Release build 0 warnings, `dotnet format
  --verify-no-changes` exit 0 (2026-12-17, #55).

### 3.4b Error codes
- [x] Same email again → 400 `account.email_already_used`.
  Evidence: `R2_The_same_email_cannot_sign_up_twice` → 400 `["account.email_already_used"]` (Identity's
  `DuplicateEmail`/`DuplicateUserName` mapped in `AccountIdentity`), no player written; `dotnet test RankingUp.sln -c Release
  --no-build` → 2/10/49. Against compose: `{"success":false,"errors":[{"code":"account.email_already_used","args":{}}]}` 400
  (2026-12-17, #56).
- [x] A short password → `account.password_too_short`.
  Evidence: `R2_A_password_shorter_than_8_characters_creates_nothing` → 400 `["account.password_too_short"]` with `args.min`
  = 8 (Identity's `PasswordTooShort`). Against compose: `{"code":"account.password_too_short","args":{"min":8}}` 400
  (2026-12-17, #56).
- [x] The locked-out sign-in → `auth.locked_out`.
  Evidence: `R2_Five_wrong_passwords_in_a_row_block_sign_in_until_the_lockout_ends` → attempts 1–4 `auth.invalid_credentials`,
  the 5th and the right password `auth.locked_out`. Against compose: 4 × `auth.invalid_credentials`, then 2 ×
  `auth.locked_out` (2026-12-17, #56).
- [x] Every error response in the suite has a `code` and no Portuguese text.
  Evidence: the journeys' `ApiResponse.ReadAsync` fails on any non-2xx response that is not exactly `{ success: false,
  errors: [{ code, args }] }` with catalog codes and ASCII only; `ErrorCodesJourneyTests` covers shape validation
  (`account.name_required`, one `club.*_required` per field), unreadable bodies (`request.field_invalid { field }`), a
  notification (`club.not_found`) and a `BusinessRuleException` (`club.not_found`); 401 → `auth.sign_in_required`;
  `GlobalExceptionHandlerTests` → 500 `server.unexpected_error` without details. With the model-state factory removed the
  journeys fail ("Expected:<2>. Actual:<5>", ProblemDetails). `grep` for Portuguese strings in `Source/**/*.cs` → only an
  internal `ArgumentException` that never reaches a response (2026-12-17, #56).
- [x] A test enforces the `context.rule_snake_case` format, uniqueness, and keeps `doc/error-codes.md`
  in sync.
  Evidence: `ErrorCatalogTests` (`RankingUp.Architecture.Tests`, 5 tests): one catalog per context, format + context prefix,
  each code once, every DataAnnotations `ErrorMessage` a catalog code, `doc/error-codes.md` lists every code once and no
  other. Removing the `club.city_too_long` row → "Missing in doc/error-codes.md: club.city_too_long" (2026-12-17, #56).
- [x] Smoke passes.
  Evidence: `docker compose -p rankingup-phase3 down -v && … up --build --wait` → exit 0, `api` and `postgres` healthy;
  `./Scripts/smoke_local.sh` → "smoke OK"; no errors in the API log; `dotnet restore` OK, Release build 0 warnings,
  `dotnet format --verify-no-changes` exit 0 (2026-12-17, #56).

### 3.4c Protected writes, REST routes and legacy names
- [x] Join a club without signing in → 401 `auth.sign_in_required`.
  Evidence: `ProtectedWritesJourneyTests.R2_Joining_a_club_without_signing_in_asks_to_sign_in` → `POST
  /api/clubs/{id}/membership-requests` without a token 401 `["auth.sign_in_required"]`, no `PlayerClubs` row; signed in →
  201 and the row; `R2_Joining_a_session_queue_…` → 401 too; `Every_write_without_a_token_answers_401_…` sends all 23
  writes without a token → 401 each; `Every_write_requires_sign_in_and_every_read_but_me_is_public` checks the endpoint
  metadata (removing `[Authorize]` from `ApiController` fails both); the user comes from the token, never the body
  (`CreatePersonId` = the signer's `Users.Id` with `userId: 999999` in the body). Against compose: 401
  `{"success":false,"errors":[{"code":"auth.sign_in_required","args":{}}]}`. `dotnet test RankingUp.sln -c Release
  --no-build` → 2/10/68 (2026-12-17, #57).
- [x] `grep -rn 'Notificacoes\|ItensPerPage\|TornamentId\|joinned\|GetInicialData' Source` is empty.
  Evidence: the grep prints nothing (exit 1). JSON ids are `id`/`<thing>Id` instead of `uuId`/`<thing>UUId`; the SignalR
  event is `joined`; `TotalItens` → `TotalItems` as well (2026-12-17, #57).
- [x] `doc/api-routes.md` lists every old route and its replacement.
  Evidence: the 41 `[Http…]` routes of `main`'s controllers, extracted with `git show origin/main:…Controller.cs | grep`,
  are each found in `doc/api-routes.md` (0 missing), with the field map (`uuId` → `id`, …) and the sign-in column
  (2026-12-17, #57).
- [x] `smoke_local.sh` is replaced by the first journeys.
  Evidence: `Scripts/smoke_local.sh` removed; `SessionJourneyTests` runs its checks through the REST routes (seeded sport
  "Table tennis", ≥ 1 club, ≥ 2 players, create → start → 2 participants → queue 2 → match from the queue → 11-5 →
  finish → `isFinish`, "11 - 5", one player with 1 win, found by the search); manual twin
  `Test/Journeys/ranking-session.http`. Framework responses (owner, 2026-12-17) have the envelope: 404
  `request.route_not_found`, 405 `request.method_not_allowed`, 415 `request.unsupported_media_type`
  (`ErrorCodesJourneyTests`; without `UseStatusCodePages` they fail with "has no error envelope: ''"), 413
  `request.body_too_large` (`GlobalExceptionHandlerTests`). `docker compose -p rankingup-phase3 down -v && … up --build
  --wait` → exit 0, `api` and `postgres` healthy; the `.http` steps run with curl → the same results, old route 404, no
  errors in the API log; `dotnet restore` OK, Release build 0 warnings, `dotnet format --verify-no-changes` exit 0
  (2026-12-17, #57).

### 3.5 Auto-queue match in the join transaction
- [x] A failing automatic match creation leaves no participant, queue entry or match, and publishes no
  event.
  Evidence: `AutoQueueMatchTransactionTests.Join_whose_automatic_match_fails_leaves_no_participant_queue_entry_or_match_and_publishes_no_event`
  (started `autoQueue` session, player one queued, the match repository inserts the match then throws on player two's
  join) → 0 commits, still 1 participant, 1 active queue entry, 0 removed entries, 0 matches, no live update. With
  `main`'s `RankingPlayerAppService`/`RankingGameAppService` it fails ("Assert.AreEqual(1, await
  CountParticipants(session))": the join was already committed) (2026-12-17, #59).
- [x] The normal path writes participant, queue entries and match in one commit.
  Evidence: `AutoQueueMatchTransactionTests.Join_that_fills_the_queue_writes_participant_queue_entries_and_match_in_one_commit`
  → player two's join commits once (counted through an `IUnitOfWork` decorator), then 2 participants, both queue entries
  removed, 1 match, live updates `PlayerAdded` then `GameCreated`. With `main`'s services it fails
  ("Assert.AreEqual(1, commits.Count)": two commits). Against compose: started `autoQueue` session, two joins → 201 each,
  `GET …/participants` 2, `GET …/queue` 0, `GET …/matches?isFinished=false` 1 (2026-12-17, #59).
- [x] Starting an `autoQueue` session with queued players and finishing a match create their automatic match in the
  same commit, or write nothing (owner, option A on PR review).
  Evidence: `AutoQueueMatchTransactionTests`: `Start_with_queued_players_…_in_one_commit` → 1 commit, session started,
  queue 0, 1 match, `RankingStarted` then `GameCreated`; `Start_whose_automatic_match_fails_…` → 0 commits, session not
  started, 2 active queue entries, 0 matches, no live update; `Start_whose_match_a_rule_blocks_…` (one queued player) →
  started, 1 commit, no match; `Finishing_a_match_writes_…_in_one_commit` → 1 commit, match finished, queue 0, 2
  matches, `GameFinished`, `RankingTable`, `GameCreated`; `Finishing_a_match_whose_next_match_fails_…` → 0 commits,
  match still open, queue unchanged, 1 match, no live update. On the branch's previous commit (46ac6cf) these 5 fail
  ("Assert.AreEqual(1, _commits.Count)" / "Assert.AreEqual(0, _commits.Count)"). Against compose: `PUT
  /api/matches/{id}` 11-5 finished → 200, queue 0, 1 open of 2 matches; a session with two queued players started → 204,
  queue 0, 1 open match (2026-12-17, #59).
- [x] Smoke (or, from 3.4c on, the journeys) passes.
  Evidence: `dotnet test RankingUp.sln -c Release --no-build` → 2/10/75 passed, journeys included; `docker compose -p
  rankingup-phase3 down -v && … up --build --wait` → exit 0, `api` and `postgres` healthy, no errors in the API log;
  `dotnet restore` OK, Release build 0 warnings, `dotnet format --verify-no-changes` exit 0 (2026-12-17, #59).

---

## Phase 4 — Continuous deployment to staging

### 4.1a Publish the image
- [x] A merge to `main` publishes the image tagged with the commit and moves `staging` to it; `docker run` of
  the published image answers `/health/ready` with that commit.
  Evidence: merge of #64 → CI job "Publish image (staging)" succeeded; an anonymous `docker pull` of `:staging` and
  of `:ce09a64e…` works (the package is public, linked to the public repository); `docker run` of `:staging` →
  `/health/live` `{"status":"Healthy","commit":"ce09a64e593208879699c2a0293b8a75800d5946"}` (2026-12-18, #64).
- [x] Integration tests: `/health/ready` returns the commit; a request over the sign-up or sign-in limit gets
  429 `request.too_many_requests` with the envelope; the limit partitions by the IP from the configured header;
  the API starts in `Staging` and serves Swagger.
  Evidence: `StagingJourneyTests` (4 tests); `dotnet test RankingUp.sln -c Release --no-build` → 2/10/79 passed;
  `docker compose up --build --wait` healthy, `/health/ready` → `{"status":"Healthy","commit":"local"}`, the 11th
  sign-in from one IP → 429 `request.too_many_requests`; an image built with `--build-arg GIT_COMMIT=<sha>` reports
  that commit in `/health/live` (2026-12-18).
- [x] Every CI gate passes.
  Evidence: PR #64 and the `main` run after its merge: build/test/format, Docker image and publish all green
  (2026-12-18).

### 4.1b Staging running with automatic deploy
- [x] Merging a pull request updates staging without manual steps, and staging reports the merge
  commit in `/health/ready`.
  Evidence: the merge of #68 was deployed by the environment on its own: commit status `deploy/staging` success
  on `592d3ae`, and the public `/health/ready` → `{"status":"Healthy","commit":"592d3ae…"}` (2026-12-18).
- [x] A migration that fails on purpose stops the deploy and staging keeps the previous version.
  Evidence: a throwaway commit (`668d945`, never merged, branch deleted) added `0004` with `SELECT 1 / 0`; its image,
  built by hand under a test tag, was pointed to by `staging` → `deploy/staging` failure "Migration failed; previous
  version kept", `/health/ready` still `592d3ae`, `0004` not recorded in `schemaversions`; `staging` moved back →
  success again (2026-12-18).
- [x] The application's database role cannot create tables.
  Evidence: `CREATE TABLE` as the application role → `permission denied for schema public` (2026-12-18).
- [x] The `.http` journeys pass against the staging base URL, and a SignalR connection opens.
  Evidence: every request of `ranking-session.http` and `sign-up.http` (lockout included) replayed against staging
  with the statuses and codes written; the 11th sign-in from one IP → 429 while another IP still gets 400; SignalR
  negotiate offers WebSockets and the WebSocket upgrade answers 101 (2026-12-18).

### 4.1c Backups and monitoring
- [ ] Yesterday's backup exists and the restore drill passes.
- [ ] Uptime and resource alerts exist, and one was received on purpose.
- [ ] Every item of the local infrastructure document's verification checklist passes.

---

## Phase 5 — The main workflow

### 5.1 Clubs (journey "Riverside TT Club")
- [ ] Ana creates Riverside → club exists, "Owner: Ana", no approval step.
- [ ] Bruno asks to join → "Request sent", Bruno not in members.
- [ ] Ana approves → Bruno in members and in his "My clubs".
- [ ] Carla's request rejected → Carla sees the decline.
- [ ] Bruno also joins Northside → his "My clubs" lists both.
- [ ] As member, Bruno creating a session → 403 `club.admin_required`; `myRole` is `member`.
- [ ] Only Ana can change roles and turn the subscription on.
- [ ] Moving the pin and reloading returns the adjusted point; prices in BRL, times in
  America/Sao_Paulo.

### 5.2 Matches and friendlies (journey "Friendly Ana vs Bruno")
- [ ] No format → `match.format_required`.
- [ ] `11-7, 9-11, 11-5, 11-8` → "Ana 3–1 Bruno (…)", "Waiting for Bruno to confirm".
- [ ] `11-10` → `match.game_not_won_by_two { game: 1 }`; `12-10` accepted.
- [ ] Best of 5 with `11-7, 11-5` → `match.winner_needs_games { games: 3 }`.
- [ ] Four games with 3–0 after the third → `match.ended_after_game { game: 3 }`.
- [ ] Games-won only ("2–1") accepted in a friendly.
- [ ] Ana edits game 4 → confirmations reset; Bruno sees `canEdit: false`.
- [ ] Bruno confirms → "Confirmed"; a second friendly disputed by Bruno → "Friendly discarded".
- [ ] Both histories list the confirmed match tagged "Friendly"; the discarded one never counts.

### 5.3 Ratings
- [ ] New player → both ratings "1500 (provisional)".
- [ ] Domain test: both past 20 matches → +8/−8.
- [ ] Domain test: both within 20 → +16/−16.
- [ ] Domain test: at 1500, provisional beats established → +16 winner, −8 loser.
- [ ] Domain test: discarded or unconfirmed → no change.
- [ ] Domain test: 25 session matches → general not provisional, competition still provisional.
- [ ] Journey: confirmed friendly → general shows Ana 1516, Bruno 1484; competition still 1500.
- [ ] Journey: unconfirmed friendly, fake clock +24 h, job runs → "Confirmed" and ratings changed.

### 5.4 Session (a): create and join (journey "Friday Night Ranking", part 1)
- [ ] Without a token, `GET` the session → 200 with queue and tables; joining → 401.
- [ ] Admin creates "Friday Night Ranking", best of 3, 2 tables, automatic, visitor price 10 → "Open",
  queue empty.
- [ ] Ana (member) joins → in queue, no price.
- [ ] Bruno (visitor) joins → in queue, "Visitor fee: 10"; organizer sees "Not paid", marks paid →
  "Paid".
- [ ] Club without subscription → `session.visitor_price_requires_subscription`.
- [ ] Ana, Bruno, Carla, Diego join → queue "1. Ana, 2. Bruno, 3. Carla, 4. Diego" whatever their
  ratings.

### 5.5 Session (b): pairing, tables and results
- [ ] Domain tests reproduce every R21–R23 example.
- [ ] Journey: automatic calling fills Table 1 and Table 2; Eva "Waiting for a free table".
- [ ] Journey: Ana beats Bruno → next match called at once; Ana and Bruno at the end, Ana ahead; match
  "Waiting for confirmation".
- [ ] Journey with manual calling: "Table 1 — free" until the organizer calls the next match.
- [ ] Integration test: two parallel "Call next match" on one free table create exactly one match.

### 5.6 Session (c): no-show, disputes and closing
- [ ] Journey reproduces the spec's closing table exactly, total wins = total losses, "Not paid" next
  to unpaid visitors, 0/0/0 for a player who never played.
- [ ] Close with an open dispute → `session.dispute_unresolved { match: "Ana vs Bruno" }`; after "Keep
  result", close works.
- [ ] After closing: join → `session.closed`; no match is called.
- [ ] Skip once → end of queue with "Skipped 1×"; second skip → removed, can rejoin at the end.

### 5.7 Session (d): live updates
- [ ] Two hub connections (one anonymous) receive the new queue within 2 seconds after Eva joins.

### 5.8 Competition (a): creation and registration (journey "Riverside Open", part 1)
- [ ] Without subscription → `competition.requires_subscription`; owner turns it on → allowed at once.
- [ ] Fee 50 / member price 30: Ana "Price: 30 (member price)", Bruno "Price: 50"; both "payment
  pending" until marked paid.
- [ ] Fake clock 28 Feb / 16 Mar → `competition.registration_not_open` / `registration_closed`.
- [ ] 16 places full → Gabi "#1 on the waiting list"; a withdrawal → Gabi registered.

### 5.9 Competition (b): groups
- [ ] 16 players, "groups of 4, 2 qualify": the 4 top-rated head different groups; 5th–8th go D, C, B,
  A.
- [ ] 18 players → groups of 5, 5, 4 and 4.
- [ ] Ana above Bruno on equal wins because she beat him.
- [ ] Three-way circle ordered by games ratio of those matches, then points ratio.
- [ ] Group result without per-game scores → `match.game_scores_required`.

### 5.10 Competition (c): knockout and walkover
- [ ] Quarterfinals 1A×2B, 1B×2A, 1C×2D, 1D×2C; group winners on opposite sides; no same-group pair.
- [ ] 3 groups × 2 → bracket of 8 with 2 byes to the two best group winners; no same-group pair.
- [ ] Third-place match on → semifinal losers play it; off → no such match.
- [ ] Best-of-5 walkover → "Ana 3–0 Bruno (W.O.)", ratings and provisional counts unchanged (2–0 / 4–0
  for best of 3 / 7), in both histories.
- [ ] Journey runs to "Champion: Ana"; competition and general ratings changed.

### 5.11 Discovery
- [ ] Carla without opt-in never appears; with opt-in "about 3 km away".
- [ ] Carla's stored point differs from the one she sent and sits on the grid; moving the searcher a
  few hundred meters does not change her distance in steps finer than 1 km.
- [ ] An automated check fails if any player-discovery response contains latitude, longitude or
  address.
- [ ] Player card: name, sport, clubs, distance, no contact fields.
- [ ] "Clubs near me": "Riverside — 1.2 km" before "Northside — 4.8 km".

---

## Phase 6 — Final acceptance

### 6.1 The whole main workflow, end to end
- [ ] Journey "A season at Riverside" is green in CI.
- [ ] The `.http` version runs against staging and every response matches the spec's "Screen shows".
- [ ] `grep -rhoE 'R[0-9]+a?_' Test | sort -u` lists all 35 rules.
- [ ] `README.md` status table and `current-state.md` describe what the API now does.

---

## Spec coverage

One item per acceptance criterion. **Step** is where the plan verifies it.

### 1. Sports
- [x] **R1** Table tennis is the only sport offered anywhere. — Step 1.5
  Evidence: the API's only sport source is the `Sports` table (`GET /api/Sport/GetAll`, `GetSportById`); it
  holds only "Table tennis" and the smoke check enforces it (2026-12-17, #39).

### 2. Accounts, clubs and players
- [x] **R2** Sign up creates an account and a single player profile together. — Step 3.4a
  Evidence: `R2_SignUp_gives_an_account_and_its_player_profile_together` green on main CI (c55e9b0) (2026-12-18, #60).
- [ ] **R2** Joining a queue, club or competition without signing in asks to sign in. — Steps 3.4c, 5.8
  Pending: queue and club are covered (`R2_Joining_a_session_queue_without_signing_in_asks_to_sign_in`,
  `R2_Joining_a_club_without_signing_in_asks_to_sign_in`, green on main CI); competitions arrive in step 5.8, which ticks
  this item with its own test.
- [x] **R2** Errors come as codes so the app shows them in the chosen language (PT/EN). — Step 3.4b
  Evidence: `R2_A_rule_reported_as_a_notification_answers_its_code`, `R2_A_rule_raised_as_an_exception_answers_its_code`
  and the journeys' check that every error response carries only catalog codes, green on main CI (c55e9b0)
  (2026-12-18, #60).
- [x] **R2** Repeated wrong passwords block sign-in for a while. — Step 3.4a
  Evidence: `R2_Five_wrong_passwords_in_a_row_block_sign_in_until_the_lockout_ends` green on main CI (c55e9b0)
  (2026-12-18, #60).
- [ ] **R3** Join request is pending; the player is not a member yet. — Step 5.1
- [ ] **R3** Owner or admin approves → member, listed under "My clubs". — Step 5.1
- [ ] **R3** Owner or admin rejects → not a member, the player sees the decline. — Step 5.1
- [ ] **R4** A player can be a member of several clubs. — Step 5.1
- [ ] **R4a** Any signed-in user creates a club at once and becomes its owner. — Step 5.1
- [ ] **R5** Only the owner manages roles and subscription; admins approve, create, mark payments,
  resolve disputes; members only take part. — Step 5.1
- [ ] **R6** Members get the member price; non-members pay the regular price. — Step 5.8
- [ ] **R7** Without opt-in a player never appears in nearby players. — Step 5.11
- [ ] **R7** With opt-in only a rounded distance is shown; the exact point is never kept. — Step 5.11
- [ ] **R8** Player card has name, sport, clubs, distance; no contact. — Step 5.11
- [ ] **R9** Club address becomes a pin the admin can adjust; it persists. — Step 5.1
- [ ] **R9** Prices in the club's currency, times in the club's time zone. — Step 5.1
- [ ] **R9** "Clubs near me" lists clubs with distance, closest first. — Step 5.11

### 3. Matches
- [ ] **R10** Format is always chosen (best of 3, 5 or 7), nothing preselected. — Step 5.2
- [ ] **R11** Game-by-game result computes games won and winner. — Step 5.2
- [ ] **R12** A game not won at 11+ by 2 is rejected, pointing at the game. — Step 5.2
- [ ] **R12** The winner must have exactly the games needed; extra games are rejected. — Step 5.2
- [ ] **R12a** Competition match without per-game scores is rejected. — Step 5.9
- [ ] **R12a** Session match or friendly with games won only is accepted. — Step 5.2
- [ ] **R13** A result entered by an organizer is final at once. — Step 5.5
- [ ] **R13** A player's result is pending until the opponent confirms. — Step 5.2
- [ ] **R14** The author edits until confirmed; edits reset confirmations. — Step 5.2
- [ ] **R14** No "Edit" on a confirmed result or someone else's result. — Step 5.2
- [ ] **R15** Closing a session or competition confirms pending, undisputed results. — Steps 5.6, 5.10
- [ ] **R15** A friendly is confirmed automatically 24 hours after entry. — Step 5.3
- [ ] **R16** A disputed session or competition match is decided by the organizer. — Step 5.6
- [ ] **R16** A disputed friendly is discarded and counts for nothing. — Step 5.2
- [ ] **R17** A confirmed friendly shows as "Friendly" and changes only the general ranking. —
  Steps 5.2, 5.3

### 4. Real-Time Ranking session
- [ ] **R18** An admin creates a session that opens for joining. — Step 5.4
- [ ] **R19** Members join free. — Step 5.4
- [ ] **R19** Visitors join at once, see the fee, and the organizer marks them paid. — Step 5.4
- [ ] **R19** Without a subscription there is no visitor price. — Step 5.4
- [ ] **R20** The queue follows arrival order only. — Step 5.4
- [ ] **R20** Joining mid-session enters last and does not affect matches in progress. — Step 5.5
- [ ] **R21** The first waiting player faces the next one. — Step 5.5
- [ ] **R21** Never the opponent just played; that opponent stays first in line. — Step 5.5
- [ ] **R21** With only two players, they play each other again. — Step 5.5
- [ ] **R22** Automatic calling fills a free table without a click. — Step 5.5
- [ ] **R22** Tables cap simultaneous matches. — Step 5.5
- [ ] **R22** Manual calling waits for "Call next match". — Step 5.5
- [ ] **R23** Entering a result frees the table and requeues winner then loser, before
  confirmation. — Step 5.5
- [ ] **R24** First skip sends the player to the end with "Skipped 1×". — Step 5.6
- [ ] **R24** Second skip removes the player, who can rejoin at the end. — Step 5.6
- [ ] **R25** Queue and tables update live on every open screen. — Step 5.7
- [ ] **R25** A signed-out viewer sees live updates; any action asks to sign in. — Steps 5.4, 5.7
- [ ] **R26** Closing blocks joining and calling, confirms pending results and shows the summary. —
  Step 5.6
- [ ] **R26** An unresolved dispute blocks closing until resolved. — Step 5.6
- [ ] **R26** Ties ordered by win %, then games balance. — Step 5.6
- [ ] **R26** A player who never played shows 0/0/0. — Step 5.6

### 5. Competitions
- [ ] **R27** Without a subscription a club cannot create competitions. — Step 5.8
- [ ] **R27** The owner turns the subscription on and competitions unlock at once. — Steps 5.1, 5.8
- [ ] **R27** Format is groups + knockout, singles only. — Step 5.8
- [ ] **R28** Registration with a fee is "payment pending" until marked paid. — Step 5.8
- [ ] **R28** Without a subscription a fee cannot be set. — Step 5.8
- [ ] **R28a** Registration outside the window is refused. — Step 5.8
- [ ] **R28a** A full competition puts new registrations on the waiting list. — Step 5.8
- [ ] **R28a** A withdrawal before closing moves the first waiting player in. — Step 5.8
- [ ] **R28a** A withdrawal after closing turns remaining matches into walkovers. — Steps 5.8, 5.10
- [ ] **R29** Top competition-rated players head different groups. — Step 5.9
- [ ] **R29** The rest follow snake order; uneven counts give some groups one extra player. — Step 5.9
- [ ] **R29** Two tied players are separated by head-to-head. — Step 5.9
- [ ] **R29** Three or more tied: matches among them, by wins, games ratio, points ratio. — Step 5.9
- [ ] **R29** Knockout uses standard crossing, winners on opposite sides, no same-group first
  round. — Step 5.10
- [ ] **R29** Qualifiers not a power of two: byes for the best group winners. — Step 5.10
- [ ] **R29** Third-place match only when the organizer turns it on. — Step 5.10
- [ ] **R29** An unresolved dispute blocks the dependent phase and closing. — Step 5.10
- [ ] **R29a** A walkover is a win by all needed games at 11-0, with no rating change. — Step 5.10
- [ ] **R29a** A walkover shows as "W.O." in history and does not count toward the 20 matches. —
  Step 5.10

### 6. Rankings
- [ ] **R30** A confirmed competition match changes both rankings. — Step 5.10
- [ ] **R30** A confirmed session match or friendly changes only the general ranking. — Steps 5.3, 5.6
- [ ] **R31** New players start at 1500, provisional. — Step 5.3
- [ ] **R31** Both past 20 matches → ±8 at equal ratings. — Step 5.3
- [ ] **R31** Both within 20 matches → ±16 at equal ratings. — Step 5.3
- [ ] **R31** Mixed status: each player moves by their own K. — Step 5.3
- [ ] **R31** Unconfirmed or discarded matches change nothing. — Step 5.3
- [ ] **R31** Each ranking counts its own matches for the provisional period. — Step 5.3
