# Rank Up — Build Plan: from Today's Repository to the Main Workflow in the API

Approved by the owner on 2026-12-14. Building starts another day.

## Context

Rank Up's product is fully specified ([spec-main-workflow.md](spec-main-workflow.md), R1–R31) and its
technical decisions are recorded ([tech-plan.md](tech-plan.md), decisions 1–26). The code is still the
old API: 16 slice projects, AutoMapper, three database providers, no migrations, no auth, no CI, an
in-memory event queue, and session rules that differ from the spec (see
[current-state.md](current-state.md)).

This plan takes the repository from that state to **the whole main workflow working in the API**:
accounts, clubs, matches, ratings, Real-Time Ranking sessions, competitions and discovery. The web
app is **not** built here. Each step is checked by playing the spec's screens ("You do / Screen
shows") directly against the API: the **imaginary web app**.

Rules followed throughout:
- The tech plan's decisions are followed. Where I disagree or had to fill a gap, it is said in
  [Disagreements and gaps](#disagreements-and-gaps), approved with this plan.
- Patterns come from EquinoxProject and AbcCompany, as agreed (see [Reference patterns](#reference-patterns)).
- Every step is one small pull request; the system runs after each one.
- Questions the docs left open were asked while planning and answered by the owner on 2026-12-14:
  see [Decisions taken while planning](#decisions-taken-while-planning). Nothing is left open.

Out of scope: adapting `rankingup-front` (it stops working at step 3.4c and is adapted once, after
this plan), production deploy, and everything in [future-feature.md](future-feature.md).

---

## How "done" is checked

### Definition of done for every step

1. The pull request's CI is green (from step 0.4 on).
2. The step's own **Done when** checks pass, run by you.
3. Until step 3.4c, `./Scripts/smoke_local.sh` against `docker compose up` still passes: the old
   contract is untouched except for error texts (3.4b). From 3.4c on, the journeys replace it.

### The imaginary web app (two forms, as chosen)

- **Automated journeys** (the CI gate): C# tests in `Test/RankingUp.Integration.Tests/Journeys/`,
  using `WebApplicationFactory` + Testcontainers PostgreSQL. Each test reads like the spec: a comment
  with the screen, the API call the screen would make, and asserts on what the screen would show.
  Test names carry the rule: `R21_FirstWaitingPlayerFacesNextOne`.
- **Manual journeys** (for you): one `.http` file per journey in `Test/Journeys/`, in VS Code REST
  Client format (free extension; the repo already has `.vscode/`). Base URL points to
  `docker compose` locally or to staging. You run them request by request and compare the responses
  with the spec's "Screen shows".

Domain rules are also tested directly in `Test/RankingUp.Domain.Tests/` with the spec's examples
(e.g. `11-10` rejected with `match.game_not_won_by_two { game: 1 }`).

---

## Phase 0 — Safety net first

Goal: every later change is gated by CI. No behavior change.

### 0.0 Record the decisions taken while planning — done with this plan's pull request
- Product answers (Elo, walkover, groups, tie-breaks, knockout, location, session viewing, sign-in
  lockout) went to `product-decisions.md` and the matching rules of `spec-main-workflow.md`;
  technical answers (Identity core, token, routes, unit of work, packages, image architecture,
  infrastructure kept out of the repository) went to `tech-plan.md` (decisions 22–26 and the marked
  changes); `CLAUDE.md`, `AGENTS.md` and `README.md` point to this plan and stop recommending
  `TransactionScope`.
- **Done when:** every row of [Decisions taken while planning](#decisions-taken-while-planning) is
  findable in those docs, and nothing there contradicts this plan.

### 0.1 Fix `.gitignore`
- Ignore `**/bin`, `**/obj`, `TestResults/`, `.env`, IDE folders.
- **Done when:** after `dotnet build RankingUp.sln -c Release`, `git status` shows nothing new.

### 0.2 `Directory.Build.props` + `Directory.Packages.props`
- Target framework, ImplicitUsings, Nullable defaults in one place; central package versions with
  **no version changed**.
- Turn on NuGet Audit for transitive packages with high/critical advisories as restore errors
  (`NU1903`, `NU1904`) — this is how the "no vulnerable package" gate (decision 19) works without a
  script.
- **Done when:** `grep -rn 'Version=' Source Test --include=*.csproj` returns nothing; `dotnet list
  package` shows the same versions as before; build and tests pass.

### 0.3 Strict `.editorconfig`
- Unused usings and unused variables are build errors (Equinox's `.editorconfig`, without its
  IDE0058, which the tech plan did not adopt). Run `dotnet format` once over the solution.
- **Done when:** build passes; adding an unused `using` to any file breaks `dotnet build`;
  `dotnet format --verify-no-changes` exits 0.

### 0.4 CI workflow (GitHub Actions)
- On pull requests and `main`: restore (with NuGet cache), build Release, all tests,
  `dotnet format --verify-no-changes`, NuGet Audit (from 0.2), Docker image build (`linux/amd64`).
- **Done when:** this PR shows a green check; a throwaway branch with a failing test shows red;
  the Actions run takes a few minutes, not tens (2,000 min/month budget).

### 0.5 Dependabot
- Weekly for NuGet, GitHub Actions and Docker; minor/patch grouped; majors left for your approval
  (decision 21).
- **Done when:** GitHub → Insights → Dependency graph → Dependabot lists the three ecosystems, and
  the first run opens at most one grouped PR per ecosystem.

---

## Phase 1 — Clean up the running system

Goal: the preparation adjustments of decision 17 and decision 10. Contract unchanged.

### 1.1 Global exception handler
- One handler returns 500 with the current envelope and no internal details; remove the `catch`
  blocks that return `ex.Message` (69 `catch (Exception` today, including no-op rethrows in
  `BaseRepository`).
- **Done when:** `grep -rn 'ex.Message' Source` is empty; with the database container stopped,
  `curl -i localhost:8080/api/Club/GetAll` returns 500 with no stack trace or SQL text; smoke passes.

### 1.2 Dockerfile
- Copy `.csproj` files and restore before copying the source (layer cache), run as a non-root user.
  The published image targets `linux/amd64` only (tech plan decision 17, as changed while planning);
  local builds keep working on any machine.
- **Done when:** `docker compose up --build` is healthy; `docker compose exec api id -u` is not 0;
  `docker buildx build --platform linux/amd64 -f Source/RankingUp.WebApp.API/Dockerfile .` succeeds;
  a second build with only a `.cs` change skips the restore layer.

### 1.3 CORS and Swagger from configuration
- `Cors:AllowedOrigins` in configuration; Swagger only outside Production.
- **Done when:** with `ASPNETCORE_ENVIRONMENT=Production`, `/swagger` returns 404; a request with
  `Origin: http://evil.example` gets no `Access-Control-Allow-Origin` header.

### 1.4 `TimeProvider` and UTC
- Inject `TimeProvider` everywhere time is read; store and return UTC. Tests use a small hand-written
  fake `TimeProvider` (no package).
- **Done when:** `grep -rn 'DateTime.Now\|DateTime.UtcNow' Source` is empty; smoke passes.

### 1.5 Table tennis only (R1)
- Remove Magic: The Gathering from the seed and the enum.
- **Done when:** `GET /api/Sport/GetAll` returns exactly one sport, "Table tennis".

### 1.6 PostgreSQL only (decision 10)
- Remove the MySQL and SQL Server strategies, `DbFactory`'s switch, `DatabaseType` and their packages.
- **Done when:** `MySqlConnector` and `Microsoft.Data.SqlClient` are gone from
  `Directory.Packages.props`; the API starts with only `DatabaseContext:ConnectionString`; smoke passes.

---

## Phase 2 — Four projects with a well-structured domain

Goal: decisions 1, 3 and 6 — the move is internal and mechanical; the contract does not change.

### 2.1 Skeleton
- Rename `RankingUp.WebApp.API` → `RankingUp.Api`; create `RankingUp.Domain`, `RankingUp.Application`,
  `RankingUp.Infrastructure`; move `RankingUp.Core` into them (`Domain/Common`,
  `Infrastructure/Persistence`, …). Nullable on in the four projects.
- Create the test projects: `RankingUp.Domain.Tests`, `RankingUp.Architecture.Tests` (NetArchTest),
  `RankingUp.Integration.Tests` (Testcontainers); move the existing Club view-model tests.
- First architecture rules (from Equinox's `tests/Equinox.Tests.Architecture`): Domain references no
  other project; Application does not reference Infrastructure; interfaces start with `I`; `Base*`
  classes are abstract.
- **Done when:** `dotnet test` runs the three new projects, including one integration test that reads
  the seeded sport from a Testcontainers database; an architecture test fails if you add a
  `using RankingUp.Infrastructure` to a Domain file; smoke passes.

### 2.2 – 2.5 Move one context per PR
Order: **Sports (2.2) → Clubs (2.3) → Players (2.4) → Tournament as Sessions + Matches (2.5)**,
following the folder layout of decision 3. For each context, in the same PR:
- move Domain/Application/Data into the four projects under the context's folder and delete the
  three old projects;
- replace its AutoMapper profile with static extension methods in
  `Application/<Context>/Mappings/` (decision 6);
- fix its nullable warnings;
- in 2.5, rename classes to the English domain names (`Tournaments` → `RankingSession`,
  `TournamentGame` → `Match`, …) keeping table names via `[Table]`, and fold
  `RankingUp.Background.Service` in. After 2.5, remove the AutoMapper packages.
- **Done when (each PR):** the old projects are gone from `RankingUp.sln`;
  `grep -rn AutoMapper Source/**/<Context>` is empty; zero nullable warnings in the moved code;
  smoke passes with **identical responses** (diff the smoke's JSON before and after).
- **Done when (after 2.5):** `RankingUp.sln` has 4 source projects + 3 test projects; no AutoMapper
  package remains.

### 2.6 Docs after the consolidation
- Update `CLAUDE.md`, `AGENTS.md`, `README.md` and `current-state.md` to the new structure.
- **Done when:** every path and command in those files exists and runs.

---

## Phase 3 — Foundations for the features

### 3.1 Versioned migrations with DbUp (decision 9)
- `0001_baseline.sql` creates today's schema with plain `CREATE TABLE` (non-destructive: no `DROP`).
  Scripts are embedded in `RankingUp.Infrastructure`; the runner is a `migrate` command of the API
  binary (see gap 3). The seed becomes a dev-only script, embedded in its own folder and run by
  `migrate --seed`, which refuses to run outside the `Development` environment.
- Compose gets a one-shot `migrate` service (same image as the API, runs `migrate --seed`); the API
  service depends on it with `condition: service_completed_successfully`. `Scripts/recreate_database.sql`
  is deleted. A local volume created before 3.1 has no `schemaversions` table: recreate it once with
  `docker compose down -v` (local seed data only).
- **Done when:** `docker compose down -v && docker compose up --build --wait` is healthy and the
  `schemaversions` table lists `0001`; running `migrate` again changes nothing; integration tests
  create their database through the same migrations; smoke passes.

### 3.2 Unit of work (approved change 1)
- One connection and one explicit transaction per use case (`IUnitOfWork`), shared by every
  repository in it; `BaseRepository` (still the only place that touches Dapper.Contrib, decision 12)
  uses it. Replaces `TransactionScope` (24 uses today).
- `IUnitOfWork` is scoped per HTTP request; the connection opens lazily on first use. Write use cases
  begin the transaction and call `CommitAsync()` explicitly; reads run without a transaction.
- **Done when:** `grep -rn TransactionScope Source` is empty; an integration test shows a use case
  that fails halfway leaves no row written; smoke passes.

### 3.3 Domain base and in-process domain events (decision 7)
- `Entity`, `AggregateRoot` (collects domain events, as AbcCompany's `BaseEntity.AddDomainEvent`),
  `ValueObject`, `Notification` with `code` + `args` (from today's `Notifiable`), `DomainEvent`.
- State changes that today happen in event handlers (queue inserts and deletes in
  `RankingEventHandler`) move into the use case itself, inside its unit of work. Domain events carry
  only side effects (SignalR updates).
- Application services dispatch collected events through MediatR **after commit**. A handler that
  fails after the commit is logged and the request still succeeds. Remove `QueueTaskEvent`,
  `QueueHostedTaskService` and `RunEventTaskService`; today's SignalR updates become MediatR handlers.
- `Notification` codes stay internal in this step: the API keeps sending today's Portuguese messages
  until 3.4b (no contract change).
- **Done when:** `grep -rn QueueTaskEvent Source` is empty; an integration test shows a rolled-back
  use case publishes no event; smoke passes **without its polling loop** (events are now immediate).

### 3.4 Authentication and the single contract break (decisions 8, 13, 14, 15; R2)
Split into three pull requests so each one stays reviewable. The front-end project has not started,
so the contract may change freely; smoke keeps passing in 3.4a and 3.4b and is replaced in 3.4c.

#### 3.4a Accounts, sign-in and JWT
- ASP.NET Core Identity **core without EF Core** (approved change 2): `AddIdentityCore<User>()` +
  `SignInManager`, with a Dapper store over the `Users` table (a new migration) implementing
  `IUserStore`, `IUserPasswordStore`, `IUserEmailStore`, `IUserLockoutStore` and
  `IUserSecurityStampStore`. Sign-in uses `CheckPasswordSignInAsync` with lockout. No
  `AddIdentityApiEndpoints`/`MapIdentityApi` (their tokens are not JWT). No new package: Identity core
  ships with ASP.NET Core.
- Rules: lockout after **5** wrong passwords in a row, for **15 minutes**; password of at least
  **8 characters**, no other complexity rule.
- Sign-up takes **name**, email and password, and creates the account **and** its player profile
  together (one account is one player).
- We issue the JWT ourselves (as Equinox's `JwtBuilder`): HS256, valid 7 days, no refresh token, fixed
  issuer and audience; the signing key comes from User Secrets or an environment variable (placeholder
  in `.env.example`), never from `appsettings*.json`. Swagger gets the "Authorize" button.
- New endpoints only (sign-up, sign-in, `GET /api/me`); existing endpoints unchanged in this step.
- Automated journeys start here (first use of `Mvc.Testing`).
- **Done when (journey "Sign up", R2):**
  - *Sign up* Ana with `ana@example.com` → 201 with Ana's player profile.
  - *Sign in* → JWT that expires in 7 days; `GET /api/me` with it → Ana's profile, a single player.
  - 5 wrong passwords in a row → sign-in blocked, even with the right password, until the lockout ends.
  - Smoke passes.

#### 3.4b Error codes
- Errors become `{ code, args }` from one catalog per context, inside today's response envelope; the
  API never sends text, only codes (R2: the chosen language lives in the app only). Identity's own
  errors are mapped to codes (e.g. `PasswordTooShort` → `account.password_too_short`).
- A test enforces the `context.rule_snake_case` format and uniqueness, and keeps `doc/error-codes.md`
  (the list the apps translate) in sync (gap 4).
- **Done when:**
  - Same email again → 400 `account.email_already_used`; a short password →
    `account.password_too_short`; the locked-out sign-in → `auth.locked_out`.
  - Every error response in the suite has a `code` and no Portuguese text.
  - The catalog test passes and `doc/error-codes.md` exists.
  - Smoke passes.

#### 3.4c Protected writes, REST routes and legacy names
- Every write requires the token; `UserId` comes from it, never from the body. Public reads follow the
  product decisions (session viewing is public, live updates included).
- Legacy names fixed: `UUId`, `Notificacoes`, `ItensPerPage`, `TornamentId`, `joinned`,
  `GetInicialData`; routes become **REST resources** (`POST /api/clubs`,
  `POST /api/clubs/{id}/membership-requests`, …). The old → new route and field map is written in
  `doc/api-routes.md` for review.
- `smoke_local.sh` is replaced by journeys covering what it checked.
- **Done when:**
  - *Join a club without signing in* → 401 with `auth.sign_in_required` ("Sign in to continue").
  - `grep -rn 'Notificacoes\|ItensPerPage\|TornamentId\|joinned\|GetInicialData' Source` is empty.
  - `doc/api-routes.md` lists every old route and its replacement.
  - The journeys replace `smoke_local.sh` and pass.

### 3.5 Auto-queue match in the join transaction (owner, 2026-12-17)
- Since 3.3, joining a started `autoQueue` session (`AddPlayer`) commits the participant and the queue
  entry, then creates the automatic match in a second transaction; if that fails the player stays
  joined and the request returns 500 (tech backlog item 3).
- The automatic match is created inside the join's own unit of work: participant, queue entries and
  match commit together or not at all. Domain events are still published after that single commit.
- Extended by the owner on PR review (2026-12-17, option A): the two other use cases that create the
  automatic match after their own commit get the same fix. Starting an `autoQueue` session with
  queued players (`StartRanking`) and finishing a match, which puts both players back in the queue
  (`UpdateGame`), create their matches in the same unit of work as the start or the score. If a rule
  blocks the match (e.g. the simultaneous-match limit), the start, the score or the join still succeeds
  without a match.
- **Done when:** an integration test shows that when creating the automatic match fails, the join
  leaves no participant, queue entry or match and publishes no event; another shows the normal path
  writes all three in one commit; the same two tests exist for the start and for finishing a match;
  smoke passes (from 3.4c on: the journeys).

---

## Phase 4 — Continuous deployment to staging (decision 20)

Hosting, network, backups, monitoring and how environments receive new versions are decided and
described **only in the local infrastructure document** (`infra/README.md`, ignored by git). This
plan keeps only what the repository provides. Best done right after 3.1, so every feature below
lands in staging as it merges.

Split into three steps (owner, 2026-12-18), run one after another: 4.1a is the only pull request with
code; 4.1b and 4.1c happen in the environment and only tick their boxes in `doc/checklist.md`.

Staging is public: the API hostname has no extra sign-in in front of it, Swagger stays on (step 1.3
hides it only in Production), and the database starts empty (`migrate --seed` stays Development-only;
the journeys create the data). Its data is disposable until phase 6: the database may be reset when a
change needs it, always telling the owner first.

### 4.1a Publish the image (repository side)
- On `main`, after every gate, a `publish` job pushes the image to GHCR tagged with the commit and moves
  the `staging` tag to it. Only that job may write packages. The package is public: the repository is
  public and the image holds no secret.
- The image carries the commit it was built from (`GIT_COMMIT` build argument → `SourceRevisionId`);
  `/health/live` and `/health/ready` answer JSON `{ status, commit }`.
- Behind the reverse proxy: forwarded headers, with the client-IP header and the trusted networks set
  by configuration (`ReverseProxy:*`), so the API sees the real client IP. `UseHttpsRedirection` goes
  away: HTTPS is enforced before the request reaches the container, which only speaks HTTP.
- Rate limiting per client IP on sign-up (`POST /api/accounts`) and sign-in (`POST /api/tokens`), limits
  in configuration; over the limit → 429 with `request.too_many_requests`. A second limit at the edge
  is described in the local infrastructure document.
- The `.http` journeys take their base URL from an environment file (`local`, `staging`) instead of a
  fixed `@baseUrl`; the staging URL is not versioned.
- `infra` added to `.dockerignore`.
- **Done when:**
  - a merge to `main` publishes `:<commit>` and `:staging`; `docker run` of the published image
    answers `/health/ready` with that commit;
  - integration tests: `/health/ready` returns the commit; the request over the limit gets 429
    with the envelope; the partition uses the IP from the configured header; the API starts with
    `ASPNETCORE_ENVIRONMENT=Staging` and serves Swagger;
  - every CI gate passes.

### 4.1b Staging running with automatic deploy (environment side)
- Built and operated following the local infrastructure document: the server pulls the `staging`
  tag, runs `migrate` first and starts the new version only if it succeeds, then reports the result as
  a commit status.
- **Done when:**
  - merging a PR updates staging without manual steps, and staging reports the merge commit in
    `/health/ready`;
  - a migration that fails on purpose (an image built by hand with a broken migration, pushed under a
    test tag and pointed to by `staging` once) stops the deploy and staging keeps the previous version;
  - the application's database role cannot create tables;
  - the `.http` journeys pass against the staging base URL, and a SignalR connection opens.

### 4.1c Backups and monitoring (environment side)
- Daily database backups with a restore drill, uptime and resource alerts, following the local
  infrastructure document.
- **Done when:**
  - yesterday's backup exists and the restore drill passes;
  - uptime and resource alerts exist and one was received on purpose;
  - every item of the local document's verification checklist passes.

---

## Phase 5 — The main workflow

Order chosen by dependency: each step only uses what the ones before it built.
Clubs → Matches → Ratings → Sessions → Competitions → Discovery. Routes below are illustrative.

Every feature step delivers: rich aggregate + value objects + error catalog (decisions 2–4), DbUp
migration, repository, lean application service (decision 5), endpoints, domain tests with the
spec's examples, the automated journey and its `.http` file. The architecture rules "no public
setters" and "aggregates reference each other only by Id" are switched on for each context as it is
rewritten.

### 5.1 Clubs — R3, R4, R4a, R5, R9 (address, currency, time zone), subscription flag of R27
- Club aggregate: owner, admins, members, membership requests, subscription flag, address + point,
  currency, time zone. Club responses include **my role** so the app can show or hide buttons (R5).
- The web app turns the address into a point with its map widget and the admin adjusts the pin; the
  API stores address + point and calls no geocoding service.
- **Done when (journey "Riverside TT Club"):**
  - Ana creates Riverside → club exists, "Owner: Ana", no approval step.
  - Bruno asks to join → "Request sent", Bruno not in members; Ana approves → Bruno in members and
    in his "My clubs"; Carla's request rejected → Carla sees the decline.
  - Bruno also joins Northside → his "My clubs" lists both (R4).
  - As member, Bruno creating a session → 403 `club.admin_required`; `myRole` is `member`.
  - Only Ana can change roles and turn the subscription on.
  - Moving the pin and reloading returns the adjusted point; prices come in BRL, times in
    America/Sao_Paulo (R9).

### 5.2 Matches and friendlies — R10–R14, R12a, R16 (friendlies), R17
- Match aggregate with `MatchFormat` (best of 3/5/7, no default) and `GameScore`; table tennis rules
  as a pure domain service; result entry, correction, confirmation and dispute; context (friendly,
  session, competition) decides whether per-game scores are mandatory.
- **Done when (journey "Friendly Ana vs Bruno"):**
  - No format → `match.format_required`.
  - `11-7, 9-11, 11-5, 11-8` → "Ana 3–1 Bruno (…)", status "Waiting for Bruno to confirm".
  - `11-10` → `match.game_not_won_by_two { game: 1 }`; `12-10` accepted.
  - Best of 5 with `11-7, 11-5` → `match.winner_needs_games { games: 3 }`; four games with 3–0 after
    the third → `match.ended_after_game { game: 3 }`.
  - Games-won only ("2–1") accepted in a friendly (competitions are checked in 5.9).
  - Ana edits game 4 → confirmations reset; Bruno sees no edit option (`canEdit: false`).
  - Bruno confirms → "Confirmed"; a second friendly disputed by Bruno → "Friendly discarded".
  - Ana's and Bruno's match history list the confirmed match tagged "Friendly" (R17); the discarded
    one is shown as discarded or not at all, and never counts.

### 5.3 Ratings — R30, R31, R15 (friendlies)
- Rating aggregate (player, sport, general | competition) and a pure Elo calculator; the rating is
  updated **in the same transaction** that confirms the match (decision 7). The 24-hour
  auto-confirmation of friendlies runs as a periodic job reading the database, using
  `FOR UPDATE SKIP LOCKED` so it stays correct with more than one instance.
- Each player moves with **their own K** (32 while provisional, 16 after), so a match between a
  provisional and an established player is not zero-sum. Walkovers never count toward the 20 matches.
- **Done when:**
  - New player → both ratings "1500 (provisional)".
  - Domain tests: both past 20 matches → +8/−8; both within 20 → +16/−16; at 1500, a provisional
    player beating an established one → +16 for the winner, −8 for the loser; discarded or
    unconfirmed → no change; 25 session matches → general not provisional, competition still
    provisional.
  - Journey: confirmed friendly → `GET /rankings/table-tennis?type=general` shows Ana at 1516 and
    Bruno at 1484; `type=competition` still 1500 for both.
  - Journey: a friendly left unconfirmed, fake clock moved 24 h, job runs → "Confirmed" and ratings
    changed.

### 5.4 Session (a): create and join — R18, R19, R20
- `RankingSession` aggregate on the existing `Tournaments` table: format, number of tables, calling
  mode, visitor price (only with subscription), participants, payment marks, queue by arrival.
- Viewing a session (queue, tables, results) is **public**; every action needs sign-in.
- **Done when (journey "Friday Night Ranking", part 1):**
  - Without a token, `GET` the session → 200 with queue and tables; joining → 401.
  - Admin creates "Friday Night Ranking", best of 3, 2 tables, automatic, visitor price 10 →
    "Open", queue empty.
  - Ana (member) joins → in queue, no price; Bruno (visitor) joins → in queue, "Visitor fee: 10",
    organizer sees "Not paid", marks paid → "Paid".
  - Club without subscription → visitor price rejected with `session.visitor_price_requires_subscription`.
  - Ana, Bruno, Carla, Diego join → queue "1. Ana, 2. Bruno, 3. Carla, 4. Diego" whatever their ratings.

### 5.5 Session (b): pairing, tables and results — R21, R22, R23
- Pure pairing service (R21); manual and automatic calling capped by tables (R22); entering a result
  frees the table and requeues winner then loser before confirmation (R23). Every queue/table change
  locks the session row with `SELECT … FOR UPDATE` (decision 11).
- **Done when:**
  - Domain tests reproduce every R21–R23 example (Ana vs Bruno; then Ana vs Carla with Bruno first in
    line; only two players → rematch).
  - Journey: automatic calling fills Table 1 and Table 2; Eva waits "Waiting for a free table"; Ana
    beats Bruno on Table 1 → the next match is called on it at once, Ana and Bruno go to the end of
    the queue with Ana ahead, and their match shows "Waiting for confirmation".
  - Journey with manual calling: "Table 1 — free" until the organizer calls the next match.
  - Integration test: two parallel "Call next match" on one free table create exactly one match.

### 5.6 Session (c): no-show, disputes and closing — R24, R26, R15, R16 (sessions)
- Skip once → end of queue with "Skipped 1×"; second skip → removed, can rejoin at the end.
  Dispute → organizer keeps or edits. Close → confirms pending results, blocks while a dispute is
  open, shows the summary sorted by wins → win % → games balance (rewrite of
  `SessionStandingsService`).
- **Done when:**
  - Journey reproduces the spec's closing table exactly (Ana 4/3/1/75%/+4 … Bruno 4/1/3/25%/−3),
    with total wins = total losses, "Not paid" next to unpaid visitors and 0/0/0 for a player who
    never played.
  - Close with an open dispute → `session.dispute_unresolved { match: "Ana vs Bruno" }`; after
    "Keep result", close works.
  - After closing: join → `session.closed`; no match is called.

### 5.7 Session (d): live updates — R25
- SignalR hub per session publishes queue, tables and results from the domain-event handlers.
  Subscribing to a session needs no sign-in (viewing is public, e.g. the club's TV).
- **Done when:** the automated journey (using `SignalR.Client`) opens two hub connections, one of
  them anonymous; Eva joins through the API, and both connections receive the new queue within
  2 seconds. The `.http` files cannot open websockets; this check is automated only.

### 5.8 Competition (a): creation and registration — R27, R28, R28a, R6
- Competition aggregate: subscription gate, fee and member price, registration window, places,
  waiting list that moves up on withdrawal, withdrawal after closing becomes walkovers.
- **Done when (journey "Riverside Open", part 1):**
  - Without subscription → `competition.requires_subscription`; owner turns it on → allowed at once.
  - Fee 50 / member price 30: Ana (member) "Price: 30 (member price)", Bruno "Price: 50"; both
    "payment pending" until marked paid.
  - Fake clock on 28 Feb / 16 Mar → `competition.registration_not_open` / `registration_closed`.
  - 16 places full → Gabi "#1 on the waiting list"; a withdrawal → Gabi registered.

### 5.9 Competition (b): groups — R29 (draw and standings), R12a
- Pure group draw: the top competition-rated players head the groups, the rest are placed in
  **snake order** by rating (A→D, then D→A, …); when players do not divide evenly, some groups get
  **one extra player**. Group matches; group standings follow **ITTF**: two players tied →
  head-to-head; three or more tied → only the matches among them count: wins, then games ratio, then
  points ratio (won ÷ lost).
- **Done when:** with 16 registered players and "groups of 4, 2 qualify", the 4 top-rated head
  different groups and the 5th–8th go D, C, B, A; with 18 players the groups have 5, 5, 4 and 4;
  Ana above Bruno on equal wins because she beat him; Ana, Bruno and Carla on equal wins after
  beating one another in a circle are ordered by the games ratio of those three matches, then by the
  points ratio when the games ratio ties too; a group result without per-game scores →
  `match.game_scores_required`.

### 5.10 Competition (c): knockout and walkover — R29 (bracket, disputes), R29a, R15
- Pure bracket builder with standard crossing. When qualifiers are not a power of two, the bracket
  is completed with **byes for the best group winners**, ranked across groups by win %, then games
  balance, then points balance (as percentages, since groups may differ in size). The organizer
  chooses whether there is a **third-place match** between the semifinal losers.
- Walkover 11-0 per game with no rating change; it shows in the players' history as W.O. and does
  not count toward the 20 provisional matches. An unresolved dispute blocks the dependent phase and
  closing; closing confirms pending results.
- **Done when:**
  - Quarterfinals are 1A×2B, 1B×2A, 1C×2D, 1D×2C with group winners on opposite sides and no
    same-group pair.
  - 3 groups × 2 qualifiers → a bracket of 8 with 2 byes, given to the two best group winners by
    the cross-group ranking; still no same-group pair in the first round.
  - Third-place match on → semifinal losers play it; off → no such match.
  - A best-of-5 walkover shows "Ana 3–0 Bruno (W.O.)", both ratings and provisional counts
    unchanged (2–0 and 4–0 for best of 3 and 7), and appears in both players' history.
  - The journey runs to "Champion: Ana"; competition and general ratings both changed for the
    confirmed competition matches.

### 5.11 Discovery — R7, R8, R9 (clubs near me)
- Player opt-in location: the point is **stored already snapped to a ~1 km grid**, so it cannot be
  triangulated by moving one's own location; the distance is shown **rounded to whole km** ("less
  than 1 km" below that); no neighborhood. Nearby players and nearby clubs, closest first, reusing
  the distance SQL in `RankingSessionRepository` (event proximity search).
- **Done when:**
  - Carla without opt-in never appears; with opt-in she shows as "about 3 km away".
  - The stored point for Carla differs from the one she sent and sits on the grid; moving the
    searcher by a few hundred meters does not change Carla's shown distance in steps finer than 1 km.
  - An automated check fails if any player-discovery response contains latitude, longitude or address.
  - Player card has name, sport, clubs, distance and no contact fields (R8).
  - "Clubs near me" lists "Riverside — 1.2 km" before "Northside — 4.8 km".

---

## Phase 6 — Final acceptance

### 6.1 The whole main workflow, end to end
- One journey, "A season at Riverside": sign-ups → club and members → friendlies → a Real-Time
  Ranking session to its summary → a competition to its champion → both rankings → discovery.
- Update `README.md` (status table) and `current-state.md` to what the API now does.
- **Done when:** the automated journey is green in CI; you run the `.http` version against staging
  and every response matches the spec's "Screen shows"; every rule
  R1–R31 is named by at least one test (`grep -rhoE 'R[0-9]+a?_' Test | sort -u` lists all 35,
  counting R4a, R12a, R28a and R29a).

---

## Changes to the decisions (approved while planning)

1. **`TransactionScope` → explicit unit of work** (changes a `CLAUDE.md` convention). Today reads open
   a new connection each and writes use another. Decision 11 (`SELECT … FOR UPDATE`) only works if the
   lock and the writes share one connection; two connections inside one `TransactionScope` make
   Npgsql escalate to a distributed transaction, which .NET does not support on Linux (the container).
   One connection + one transaction per use case is explicit and makes decision 11 possible.
2. **Decision 8 refined: Identity core without EF Core.** Still a Dapper `Users` table, Identity's
   password hashing and our own JWT, but through `UserManager`/`SignInManager` and a Dapper store,
   which brings lockout, password rules, email normalization and, later, password-reset and
   email-confirmation tokens without writing them by hand. Equinox uses Identity with EF
   (`IdentityDbContext`); only its login flow and `JwtBuilder` are followed here.
3. **Image for `linux/amd64` only** (decision 17 said multi-arch). The environments run on that
   architecture, and arm64 builds run under emulation and would spend the 2,000 free CI minutes for
   nothing.

## Disagreements and gaps

Where this plan departs from, or fills a hole in, the decisions. Approving the plan approves these.

1. **CI comes before the cleanup.** The tech plan lists CI after the preparation items; I put it at
   0.4 so every following PR is gated.
2. **Migrations run from the API binary** (`migrate` command), not from a fifth project. Same image
   for migrate and serve; keeps decision 1's four projects.
3. **Error-code list for the apps.** Decision 15 says the apps get the full list but not how. Proposal:
   `doc/error-codes.md`, kept in sync by a test.
4. **"One contract break" in practice.** I agree with decision 14 and do it at 3.4. But the features in
   phase 5 still add required fields to existing session and match endpoints (e.g. format, R10). Since
   the front is not adapted in this plan, treat the API as unstable until 6.1 and adapt the front once,
   after it.
5. **Nullable** is turned on per context during the move (phase 2), not project by project later.
6. **Elo order.** Ratings move in confirmation order, not in play order (closing a session confirms
   many matches at once; they are applied in the order results were entered). Fine for the MVP;
   saying it so it is not a surprise.

## Decisions taken while planning

Answered by the owner on 2026-12-14. Step 0.0 records them in the product and technical docs.

| Topic | Decision | Step |
|---|---|---|
| Authentication | Identity core + Dapper store, our own JWT; no EF, no `MapIdentityApi` | 3.4 |
| Token | One JWT valid 7 days; no refresh token in the MVP | 3.4 |
| Routes | REST resources at the single contract break | 3.4 |
| Language (R2) | Kept in the app only; the API sends only codes | 3.4 |
| Transactions | Explicit unit of work (one connection + transaction per use case) | 3.2 |
| Feature order | By dependency: Clubs → Matches → Ratings → Sessions → Competitions → Discovery | 5 |
| Geocoding (R9) | Done by the web app; the API stores address + point | 5.1 |
| Elo, mixed status (R31) | Each player moves with their own K (32 provisional, 16 after); not zero-sum | 5.3 |
| Walkover (R29a) | Shown in history as W.O.; does not count toward the 20 provisional matches | 5.3, 5.10 |
| Session viewing | Public, live updates included; every action needs sign-in | 5.4, 5.7 |
| Group draw (R29) | Seeds head groups, the rest in snake order by rating; uneven counts give some groups one extra player | 5.9 |
| Group tie-breaks (R29) | ITTF as written: two tied → head-to-head; three or more → matches among them only, by wins, games ratio, points ratio | 5.9 |
| Knockout byes (R29) | Byes for the best group winners, ranked by win %, games balance, points balance | 5.10 |
| Third place (R29) | The organizer chooses whether a third-place match is played | 5.10 |
| Player location (R7) | Distance only, rounded to whole km; stored snapped to a ~1 km grid; no neighborhood | 5.11 |
| Packages | `Mvc.Testing` and `SignalR.Client` approved | 3.4, 5.7 |
| Image architecture | Published for `linux/amd64` only | 0.4, 1.2 |
| Sign-in lockout (R2) | Repeated wrong passwords block sign-in for a while (from the Identity choice) | 3.4 |
| Phase 3 seed (2026-12-17) | `migrate --seed`, embedded, refused outside `Development`; one-shot `migrate` compose service | 3.1 |
| Unit of work scope (2026-12-17) | One per HTTP request, lazy connection, explicit `CommitAsync()` in writes, no transaction for reads | 3.2 |
| Domain events (2026-12-17) | State changes stay in the use case; events only for side effects, after commit; post-commit failures logged | 3.3 |
| Step 3.4 split (2026-12-17) | 3.4a accounts + JWT, 3.4b error codes, 3.4c protected writes + REST routes + names | 3.4 |
| Contract freedom (2026-12-17) | The front-end project starts later, so 3.4c may reshape every route and field | 3.4c |
| Lockout and password (2026-12-17) | 5 wrong passwords → 15 minutes locked; password ≥ 8 characters, no other rule | 3.4a |
| Sign-up fields (2026-12-17) | Name, email and password | 3.4a |
| JWT key (2026-12-17) | HS256; key from User Secrets or environment variable; fixed issuer and audience | 3.4a |
| Auto-queue match (2026-12-17) | Created in the transaction of the join, the start and the finished match (atomic); scheduled as step 3.5 | 3.5 |
| JwtBearer advisory (2026-12-17) | Pin the transitive `Microsoft.Bcl.Cryptography` to 10.0.16 until `Microsoft.IdentityModel.Tokens` depends on a fixed version (tech backlog item 4) | 3.4a |
| Hosting and infrastructure | Decided; recorded only in the local infrastructure document (`infra/README.md`, not versioned) | 4.1 |
| Step 4.1 split (2026-12-18) | 4.1a publishes the image (repository), 4.1b runs staging with automatic deploy, 4.1c adds backups and monitoring | 4.1 |
| Staging exposure (2026-12-18) | Public API hostname; Swagger on; empty database (no seed); data disposable until phase 6, reset only after telling the owner | 4.1 |
| Image visibility (2026-12-18) | Public GHCR package: the repository is public and the image holds no secret | 4.1a |
| Rate limiting (2026-12-18) | Per client IP on sign-up and sign-in, in the API (429, `request.too_many_requests`) and at the edge | 4.1a |
| Failed-migration check (2026-12-18) | An image built by hand with a broken migration, under a test tag; the CI workflow does not change for it | 4.1b |
| CORS in staging (2026-12-18) | No allowed origin until the web app exists; set by environment variable then | 4.1a |

## Packages

Already decided: `dbup-postgresql` (3.1), `Testcontainers.PostgreSql` (2.1), `NetArchTest.Rules`
(2.1), `Microsoft.AspNetCore.Authentication.JwtBearer` (3.4, implied by decision 8).

Approved while planning (both MIT, from Microsoft):
- `Microsoft.AspNetCore.Mvc.Testing` — `WebApplicationFactory` for the automated journeys (3.4).
- `Microsoft.AspNetCore.SignalR.Client` — to test R25 automatically (5.7).

Identity core needs no package: it ships with ASP.NET Core.

Added while building:
- `Microsoft.Bcl.Cryptography` — transitive pin for GHSA-jhxf-6qff-p2jg (3.4a): JwtBearer's
  `Microsoft.IdentityModel.Tokens` depends on the vulnerable 10.0.2, lifted to the patched 10.0.16; removed once
  `Microsoft.IdentityModel.Tokens` depends on a fixed version.

Removed along the way: `AutoMapper`, `AutoMapper.Extensions.Microsoft.DependencyInjection` (2.5),
`MySqlConnector`, `Microsoft.Data.SqlClient` (1.6). No version changes outside Dependabot.

## Reference patterns

| Taken from | What | Where it lands |
|---|---|---|
| AbcCompany `Source/AbcCompany.Core.Domain/Entities/BaseEntity.cs` | Entity collects domain events (`AddDomainEvent`) | `Domain/Common/AggregateRoot` (3.3) |
| AbcCompany `Source/AbcCompany.Orders.Domain/Entities/Order.cs` | Aggregate with child collections and behavior (`Cancel`) | Club, Match, RankingSession, Competition |
| AbcCompany `Source/AbcCompany.Orders.Data/Repositories/OrderRepository.cs` | Dapper multi-mapping into a dictionary (`SQLMap`); `Add`/`Update` persisting children | Every aggregate repository |
| AbcCompany `Tests/AbcCompany.Orders.Domain.Tests` | Domain tests with fakes | `RankingUp.Domain.Tests` |
| Equinox `tests/Equinox.Tests.Architecture` | NetArchTest rules | `RankingUp.Architecture.Tests` (2.1) |
| Equinox `.editorconfig` | Unused usings/variables as errors (not IDE0058) | 0.3 |
| Equinox `src/Equinox.Application/Extensions/CustomerExtensions.cs` | Manual mapping as extension methods | `Application/<Context>/Mappings/` (2.2–2.5) |
| Equinox `Infra.CrossCutting.Identity/API/JwtBuilder.cs`, `AccountController` + Swagger bearer config | Login through `SignInManager`, token issuing, "Authorize" button in Swagger | 3.4, with a Dapper store instead of `IdentityDbContext` |
| Equinox `docker-compose.yml` / Dockerfiles | Non-root container on port 8080 | 1.2 |

Not taken, by decision: Equinox's command + validator + handler per use case and event store
(decisions 4–5); AbcCompany's multi-database strategy (decision 10).

Existing code reused: `ApiController.HttpResponse` envelope (decision 13);
`Notifiable` → `Notification(code, args)`; `BaseRepository` as the Dapper.Contrib boundary;
`MediatorHandler` for event dispatch; `RankingHub` for R25; `SessionStandingsService` as the start
of R26; the distance SQL in `RankingSessionRepository` for discovery; `DatabaseHealthCheck` and the
`/health` endpoints.
