# Rank Up — API

Platform for organizing matches, competitions and sports communities, connecting players, clubs and events.
Full briefing: `doc/briefing.md` · Current state: `doc/current-state.md` · Build plan: `doc/plan-main-workflow.md` ·
Checklist: `doc/checklist.md` · Routes: `doc/api-routes.md` ·
Product decisions: `doc/product-decisions.md` · Tech decisions: `doc/tech-plan.md` · Spec: `doc/spec-main-workflow.md` ·
Future features: `doc/future-feature.md` · Technical backlog: `doc/tech-backlog.md` ·
Business map: `doc/business-map.md` · Clean code standard: `doc/clean-code.md`.

## Language

- Everything in the project is in English: code, comments, docs, commits, PRs.
- Only in-session communication with the user is in Portuguese.
- The API sends no error text, only codes (`doc/error-codes.md`, step 3.4b); the apps translate them.

## Product

- **Implemented:** clubs, players, sports (read-only), "ranking" events with a player queue,
  matches with final score, per-event standings (wins/balance), event proximity search, SignalR,
  accounts (sign-up with a player profile, sign-in with lockout, JWT, `GET /api/me`), error codes instead of text,
  protected writes and REST routes (step 3.4c).
- **Planned:** scoring by each sport's rules, championships with brackets, player ranking
  across competitions, nearby clubs and players.
- **Sports:** table tennis only at launch (R1); "Table tennis" is reference data in migration `0003`, so every environment has it.
- Do not assume unconfirmed requirements: open rules, formats and criteria are listed in `doc/`.
  Flag the question instead of inventing.

## Ongoing remodel

- Incremental evolution: the system runs at every step; do not break API contracts without an explicit decision. The
  single contract break (tech plan decision 14) is done: step 3.4c; its old → new map is `doc/api-routes.md`.
- Keep Dapper + hand-written SQL (PostgreSQL). Do not migrate to EF Core.
- Follow `doc/plan-main-workflow.md` step by step: one small PR per step, each with its own "Done when" checks,
  ticked with evidence in `doc/checklist.md` in the same PR.

## Deliveries (tech plan decision 27)

- `/plan-delivery <idea>` turns an idea into rules, decisions and steps in `doc/`; `/deliver <step>` runs one step from
  the brief (`doc/deliveries/`) to the pull request. The agents are in `.claude/agents/`: `planner` (Opus),
  `domain-developer` and `api-developer` (Sonnet), `verifier` (Haiku), `reviewer` (Opus). The owner merges.
- `opencode.json` gives OpenCode the same agents and commands from the same files: change the text in `.claude/` only.
  Claude Code runs Anthropic models; OpenCode runs OpenAI models, set in `opencode.json`.
- New and touched code follows `doc/clean-code.md`: SOLID, and less code that is easier to change.

## Commands

```bash
dotnet restore RankingUp.sln
dotnet build RankingUp.sln --no-restore          # unused usings/variables fail the build (.editorconfig)
dotnet test RankingUp.sln --no-build --no-restore
dotnet format RankingUp.sln --verify-no-changes   # CI gate; run `dotnet format` to fix
dotnet run --project Source/RankingUp.Api/RankingUp.Api.csproj
docker compose up                                # PostgreSQL 17 + one-shot `migrate --seed` + API
dotnet run --project Source/RankingUp.Api/RankingUp.Api.csproj -- migrate [--seed]   # DbUp migrations, then exit
```

Filter tests: `--filter "FullyQualifiedName~<class>"`. Swagger at `/swagger` (not in Production), SignalR at `/api/rankinghub`.

## Architecture

- .NET 10, ASP.NET Core controllers, Dapper and MediatR 12 (pinned, do not upgrade). No AutoMapper.
- Four projects: `RankingUp.Domain`, `RankingUp.Application`, `RankingUp.Infrastructure`, `RankingUp.Api`, one folder per
  context (Sports, Clubs, Players, Sessions, Matches).
- Flow: controller → application service → repository interface (Domain) → Dapper repository (`Infrastructure/Persistence`).
- SQL and Dapper multi-mapping live only in `RankingUp.Infrastructure/Persistence`.
- DI registration in `Setup/DependencyInjection.cs`; mappings are static extension methods in `Application/<Context>/Mappings`.
- Domain events (tech plan decision 7): aggregates (`AggregateRoot`: `RankingSession`, `Match`) collect them; the use
  case makes every state change itself (queue writes included) inside its transaction, then calls
  `IMediatorHandler.PublishDomainEvents` **after** `CommitAsync()`. Handlers only do side effects: SignalR updates go
  through `ISessionLiveUpdates`, implemented next to the hub in `RankingUp.Api/Hubs`. A handler that fails after the
  commit is logged and the request still succeeds.
- Errors (tech plan decisions 13 and 15, step 3.4b): `{ success: false, errors: [{ code, args }] }`, never text. Codes
  (`context.rule_snake_case`) are constants of one catalog per context (`Domain/<Context>/<Context>Errors`, plus
  `RequestErrors`/`ServerErrors` in `Api/Errors`); DataAnnotations use the code as `ErrorMessage`. A new code goes in
  its catalog **and** in `doc/error-codes.md` (`ErrorCatalogTests` checks format, uniqueness and the doc). What the
  framework answers by itself (404 route, 405, 413, 415, other 4xx) gets the envelope from `UseStatusCodePages` +
  `FrameworkErrors` (step 3.4c): no error response has an empty body.

## Conventions

- Entities: integer `Id` + public `UUId`; plural table names, kept through `[Table]` when an entity is renamed
  (e.g. `RankingSession` → `Tournaments`, `Match` → `TournamentGames`).
- Writes depend on `[Table]`, `[Computed]`, `[Write(false)]`, `[OnlyInsert]`, `[OnlyUpdate]`.
- Soft delete: `Disable(userId)` + `DeleteAsync` (performs an update). Reads filter `IsDeleted = FALSE`.
- Transactions: `IUnitOfWork` (one connection per HTTP request, opened on first use, shared by every repository).
  A write use case calls `BeginTransactionAsync()` before its writes and `CommitAsync()` after them; reads run
  without a transaction; an uncommitted transaction rolls back when the scope ends (tech plan decision 22).
  No parallel queries (`Task.WhenAll`) on repositories: they share one connection.
- Contract names (step 3.4c): resources are REST routes (`/api/clubs/{id}`, `/api/sessions/{id}/participants`); JSON ids
  are `id` and `<thing>Id` (`clubId`, `sessionId`), never `uuId`; the entity property and column stay `UUId`. The
  legacy names `GetInicialData`, `Notificacoes`, `ItensPerPage`, `TornamentId` and the SignalR event `joinned` are gone
  (`joined` now); do not bring them back. A new or changed route goes in `doc/api-routes.md`.
- OpenAPI: an action returns `ActionResult<DataResponse<T>>` or `ActionResult<ListResponse<T>>` (plus
  `[ProducesResponseType(201)]` when it creates), or `IActionResult` with `[ProducesResponseType(204)]`; the web app
  generates its types from `/swagger/v1/swagger.json` (`OpenApiDocumentTests` checks every operation).

## Configuration

- PostgreSQL only: `DatabaseContext:ConnectionString` via User Secrets or environment variables, never in
  `appsettings*.json`.
- Schema changes go in a new numbered DbUp script in `Infrastructure/Persistence/Migrations/Scripts/`; never edit an
  applied script. `migrate --seed` (demo data) is refused outside `Development`.
- Accounts (tech plan decision 8): ASP.NET Core Identity core with a Dapper store over `Users` (no EF Core, no
  `MapIdentityApi`) and our own HS256 JWT, valid 7 days. The signing key is `Jwt:SigningKey` (≥ 32 bytes) via User
  Secrets or environment variables (`JWT_SIGNING_KEY` in `.env` for compose), never in `appsettings*.json`; the API
  refuses to start without it.
- Protected writes (step 3.4c): `ApiController` is `[Authorize]`, so every action needs the token unless it is marked
  `[AllowAnonymous]`: every `GET` but `GET /api/me`, plus sign-up and sign-in. A write takes the user through
  `AsSignedInUser` (the token's subject → `Users.Id`); view models' `UserId` is `[JsonIgnore]`, never read from the
  body. `ProtectedWritesJourneyTests` enforces both rules over every endpoint.
- Infrastructure details (hosting, network, backups, deploy mechanics) are never written to versioned
  files; they live only in the local, git-ignored `infra/` folder (tech plan decision 24).

More details: `AGENTS.md`.
