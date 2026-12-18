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
- Run one test project with `dotnet test Test/<Project>/<Project>.csproj`: `RankingUp.Domain.Tests`, `RankingUp.Architecture.Tests` (NetArchTest rules) or `RankingUp.Integration.Tests` (needs Docker: Testcontainers starts PostgreSQL 17 and applies the migrations and seed through `DatabaseMigrator`).
- Focus MSTest runs with `--filter "FullyQualifiedName~<namespace-or-class>"`. The session clock tests (`Time/`, with a hand-written `FakeTimeProvider`) are in `RankingUp.Domain.Tests`; the layer and naming rules in `RankingUp.Architecture.Tests`; the migrated and seeded database, the unit-of-work rollback (`UnitOfWorkTests`), the domain events published only after the commit (`DomainEventDispatchTests`), `MigrateCommand`, `GlobalExceptionHandler` and `ClubDetailViewModel` validation tests in `RankingUp.Integration.Tests`; the error catalog rules (`ErrorCatalogTests`) in `RankingUp.Architecture.Tests`.
- Automated journeys (plan "How done is checked") live in `Test/RankingUp.Integration.Tests/Journeys/`: `RankingUpApi` hosts the real `Program` with `WebApplicationFactory` (`Microsoft.AspNetCore.Mvc.Testing`) against a Testcontainers database; test names carry the rule (`R2_…`). Their manual twins are the `.http` files in `Test/Journeys/` (VS Code REST Client). `ApiResponse` checks every error response of a journey: the error envelope with catalog codes only (plan step 3.4b).

## Runtime configuration

- The API entrypoint is `Source/RankingUp.Api/Program.cs`; run it with `dotnet run --project Source/RankingUp.Api/RankingUp.Api.csproj`.
- Configure `DatabaseContext:ConnectionString` through User Secrets or environment variables, never tracked `appsettings*.json` files. PostgreSQL is the only supported database (`DbFactory` creates the Npgsql connections; the unit of work holds one per request, the health check opens its own).
- The schema comes from DbUp migrations (tech plan decision 9): numbered scripts embedded in `Source/RankingUp.Infrastructure/Persistence/Migrations/Scripts/`, applied by `dotnet run --project Source/RankingUp.Api/RankingUp.Api.csproj -- migrate` (`Setup/MigrateCommand.cs` → `DatabaseMigrator`) and recorded in `schemaversions`. Change the schema only with a new numbered script; never edit an applied one. `migrate --seed` also runs the demo data in `Persistence/Migrations/Seed/` and is refused outside `Development`.
- `docker compose up` runs a one-shot `migrate` service (`migrate --seed`, same image) before the API starts. A local volume created before step 3.1 has no `schemaversions` table: recreate it once with `docker compose down -v`.
- Local launch profiles use `http://localhost:5216` and `https://localhost:7056`; Swagger is enabled outside Production and SignalR is mapped at `/api/rankinghub`.
- CORS allows the origins in `Cors:AllowedOrigins` with credentials: `http://localhost:5173` in `appsettings.Development.json`, none in `appsettings.json`.
- The JWT signing key is `Jwt:SigningKey` (HS256, at least 32 bytes), set through User Secrets or the `Jwt__SigningKey` environment variable, never in `appsettings*.json`; compose reads it from `JWT_SIGNING_KEY` in `.env` (placeholder in `.env.example`). The API refuses to start without it (`ValidateOnStart`); the `migrate` command does not need it.

## Architecture and wiring

- The code lives in four projects, `RankingUp.Domain`, `RankingUp.Application`, `RankingUp.Infrastructure` and `RankingUp.Api`, with one folder per context (Sports, Clubs, Players, Sessions, Matches).
- The practical flow is API controller -> application service -> domain repository interface -> repository/raw Dapper SQL in `RankingUp.Infrastructure/Persistence`. Keep SQL and Dapper multi-mapping there.
- Register services and repositories in `Source/RankingUp.Api/Setup/DependencyInjection.cs`. Mapping is by hand, with static extension methods in `Application/<Context>/Mappings`; there is no AutoMapper.
- The domain base lives in `Domain/Common`: `Entity` (integer `Id` + `UUId`), `AuditEntity`, `AggregateRoot` (collects `DomainEvent`s), `ValueObject`, and `Notification` (`Code` + `Args`, no text, collected by `Notifiable`).
- Domain events follow tech plan decision 7: an aggregate (`RankingSession`, `Match`) records them while it changes; the application service makes every state change itself, queue writes included, inside its transaction, and after `CommitAsync()` calls `IMediatorHandler.PublishDomainEvents` (`Application/Common/Messaging`, implemented by `MediatorHandler` in `Infrastructure/Messaging`), which publishes them through MediatR in order. A rolled-back use case publishes nothing. Handlers only do side effects: `SessionLiveUpdatesHandler` sends the SignalR updates through `ISessionLiveUpdates`, implemented with the hub in `RankingUp.Api/Hubs`. A handler that fails after the commit is logged and the request still succeeds. Automatic-queue matches are created by the use case right after its commit (`CreateGameUsingQueue`, its own transaction). The application project does not depend on ASP.NET Core.
- Accounts follow tech plan decision 8 (plan step 3.4a): `User` (`Domain/Accounts`, table `Users`, one account → one player through `Users.PlayerId`) is managed by ASP.NET Core Identity core (`AddIdentityCore<User>` + `AddSignInManager`, registered in `Setup/DependencyInjection.cs`) through the Dapper `UserStore` (`Infrastructure/Identity`, over `UserRepository`); the email is also Identity's user name. Rules: password of at least 8 characters with no other rule, 5 wrong passwords in a row lock sign-in for 15 minutes. `AccountAppService` reaches Identity only through `IAccountIdentity` (implemented by `AccountIdentity` in `Infrastructure/Identity`) and the token through `IAccessTokenIssuer` (`JwtAccessTokenIssuer` in `Api/Authentication`, fixed issuer `rankingup-api` and audience `rankingup-app`, subject = the user's `UUId`, valid 7 days, no refresh token). Endpoints: `POST /api/accounts` (sign-up: name, email, password → 201 with the account and its player), `POST /api/tokens` (sign-in → JWT), `GET /api/me` (`[Authorize]`). Sign-in runs in a transaction that is always committed, because a wrong password counts toward the lockout. Swagger has the "Authorize" button (`Setup/SwaggerConfig.cs`); only `[Authorize]` endpoints are marked.

## Persistence conventions

- Entities generally use an integer `Id` plus public `UUId`; table names stay plural and are kept through `[Table]` when an entity is renamed (e.g. `RankingSession` → `Tournaments`), because the schema and external contracts rely on them.
- Dapper writes depend on attributes such as `[Table]`, `[Computed]`, `[Write(false)]`, `[OnlyInsert]`, and `[OnlyUpdate]`; inspect existing entities before adding persistence fields.
- Deletes are soft deletes: call the entity's `Disable(userId)` and then repository `DeleteAsync`. `DapperRepository.DeleteAsync` intentionally performs an update.
- Normal repository reads must explicitly retain `IsDeleted = FALSE`; there is no global query filter.
- Transactions go through the unit of work (tech plan decision 22): `IUnitOfWork` (`Domain/Common/Repositories`) is scoped per HTTP request and implemented by `UnitOfWork` in `Infrastructure/Persistence`, which opens one Npgsql connection on first use; `DapperRepository` runs every command on it, inside the open transaction if any. Write use cases call `BeginTransactionAsync()` before their writes and `CommitAsync()` after them; reads run without a transaction; an uncommitted transaction is rolled back when the scope is disposed. Do not use `TransactionScope`, and do not run repository queries in parallel (`Task.WhenAll`): they share one connection.
- SQL is written for PostgreSQL (`FALSE`, `LIMIT/OFFSET`, `ON CONFLICT`); compilation alone does not prove it runs, so check new SQL against the compose database.

## Compatibility and change scope

- Treat existing names such as `UUId`, `GetInicialData`, `Notificacoes`, `ItensPerPage`, `TornamentId`, and SignalR event `joinned` as compatibility-sensitive; do not silently correct them.
- The API sends no error text (R2, tech plan decisions 13 and 15, plan step 3.4b): every error is `{ code, args }` inside `{ success: false, errors: [...] }`, built by `Api/Errors/ErrorResponse`. Codes follow `context.rule_snake_case` and are `const string`s of one catalog per context: `AccountErrors`, `AuthErrors`, `ClubErrors`, `MatchErrors`, `PlayerErrors`, `SessionErrors`, `SportErrors` in the domain, `RequestErrors` and `ServerErrors` in `Api/Errors`; `ErrorCatalog` finds them by reflection. Report a rule with `AddNotification(XErrors.Code)` (or with `args`), shape rules with the code as the DataAnnotations `ErrorMessage`; model-binding failures that are not catalog codes become `request.field_invalid { field }`. Identity's errors are mapped in `AccountIdentity`. A request without a valid token gets 401 `auth.sign_in_required` (JwtBearer `OnChallenge`). Every new code also goes in `doc/error-codes.md`: `ErrorCatalogTests` (`RankingUp.Architecture.Tests`) enforces the format, uniqueness, catalog codes in validation attributes and the doc; the journeys' `ApiResponse` fails on any error response that is not that envelope with catalog codes.
- Do not catch exceptions to return their message. `Setup/GlobalExceptionHandler.cs` turns a `BusinessRuleException` (its `Code` from a catalog) into 400 with that code and any other exception into 500 `server.unexpected_error` with no internal details.
- Nullable reference types are on in every project (`Directory.Build.props`) and the build has zero warnings; keep it that way. Namespace style is mixed (block-scoped in most of `Source`, file-scoped in `Test`): match the touched file and keep normalization out of unrelated changes.
- Never read `DateTime.Now`/`DateTime.UtcNow`: inject `TimeProvider` (registered as `TimeProvider.System`) and pass the UTC instant into domain methods and events. `DapperRepository` stamps `CreateDate`, `UpdateDate` and `DeleteDate` on insert, update and delete; tests use `FakeTimeProvider`.
- MediatR 12.x is deliberately pinned; do not upgrade it incidentally.
- Build the API image from the repository root with `docker build -f Source/RankingUp.Api/Dockerfile -t rankingup-back .`. The image listens on port 8080 and runs as the non-root `app` user (UID 1654). The Dockerfile copies every `.csproj` before restoring so source-only changes reuse the restore layer: a new or moved project must be added to that list. CI publishes `linux/amd64` only.
