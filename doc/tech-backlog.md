# Rank Up — Technical Backlog

Technical work deliberately left for later. Nothing here is scheduled or planned: an entry moves into
the [build plan](plan-main-workflow.md) only when the owner decides to do it. Each entry records why it
waits, what was checked and when to look at it again.

Related: [tech plan](tech-plan.md) · [future features](future-feature.md) (product).

## Summary

| # | Item | Risk of doing it | Gain today | Revisit when |
|---|---|---|---|---|
| 1 | Swashbuckle.AspNetCore 10 → 11 | Low | Medium | Done (2026-12-18, #60) |
| 2 | Npgsql 10 → 11 | Low (technical), Medium (policy) | Low | The move to .NET 11 is decided, a security advisory, or step 3.1 needs it |
| 3 | Auto-queue match created outside the join transaction | Low | Low | Done in step 3.5 (#59, merged 2026-12-17) |
| 4 | Remove the `Microsoft.Bcl.Cryptography` pin | Low | Low | `Microsoft.IdentityModel.Tokens` depends on `Microsoft.Bcl.Cryptography` ≥ 10.0.16 |
| 5 | Unknown session id answers 500 | Low | Low | Step 5.4 (sessions: create and join) |
| 6 | Club-join and sport-link responses carry empty ids | Low | Low | Step 5.1 (clubs) |
| 7 | Request body can choose the id of a new resource | Low | Medium | Steps 5.1 and 5.4 rewrite these writes |
| 8 | Clean code pass over the existing code | Low | Medium | The owner schedules it; phase 5 rewrites part of it anyway |

Items 1 and 2 were reviewed on 2026-12-17 and deferred by the owner. Their Dependabot pull requests (#31, #34)
were closed. Item 1 was picked up on 2026-12-18; `.github/dependabot.yml` still ignores item 2's major updates.

How they were checked: each pull request's branch merged with `main` in a separate worktree;
`dotnet list package --include-transitive` compared with `main`; Release build, tests, `docker compose`
smoke check and `/swagger/v1/swagger.json` compared with `main`.

---

## 1. Swashbuckle.AspNetCore 10.3.1 → 11.0.1

- **What changes:** Swashbuckle and `Microsoft.OpenApi` (2.7.5 → 3.11.0). v11 targets .NET 10 and 11
  and still generates OpenAPI 3.0 by default; 3.1/3.2 are opt-in.
- **What was checked:** build 0 warnings, 20/20 tests, smoke OK, generated `swagger.json` identical to
  `main`. None of v11's breaking changes (media types, XML, schema `Example`, ReDoc 3) touches our code.
- **Gains:** bug fixes, OpenAPI 3.1/3.2 available, and Swagger code written from then on uses
  `Microsoft.OpenApi` 3 directly.
- **Losses:** none observed. Swagger is off in Production (step 1.3).
- **Why it waits:** no need today (owner, 2026-12-17).
- **Revisit when:** before step 3.4 writes the JWT scheme into Swagger (doing it first avoids migrating
  that code), or if NuGet Audit flags Swashbuckle 10 / `Microsoft.OpenApi` 2.
- **How:** remove its `ignore` entry in `.github/dependabot.yml` (or bump `Directory.Packages.props`),
  then repeat the checks above. Migration guide:
  https://github.com/domaindrivendev/Swashbuckle.AspNetCore/blob/master/docs/migrating-to-v11.md
- **Done (owner, 2026-12-18, #60):** `Swashbuckle.AspNetCore` 11.0.1 (`Microsoft.OpenApi` 3.11.0); its Dependabot
  ignore entry is removed. The Swagger bearer setup from step 3.4a needed no change. Checks: restore with NuGet
  Audit, Release build 0 warnings, tests 2/10/75, `dotnet format --verify-no-changes` exit 0, compose healthy,
  `/swagger` and `/swagger/v1/swagger.json` → 200, document still OpenAPI 3.0.4 with the `Bearer` scheme on the
  24 operations that require sign-in.

## 2. Npgsql 10.0.4 → 11.0.0

- **What changes:** Npgsql, plus `Microsoft.Extensions.DependencyInjection.Abstractions` and
  `Microsoft.Extensions.Logging.Abstractions` from 10.x to 11.0.0 and a new
  `System.Diagnostics.DiagnosticSource` 11.0.0, pulled in transitively.
- **What was checked:** build 0 warnings, 20/20 tests, smoke OK, `swagger.json` unchanged. Npgsql 11
  targets `net10.0`, and none of its breaking changes applies to us (multiplexing removed, large-object
  API removed, `Npgsql.DependencyInjection` merged, `Application Name` as pool metric name).
- **Gains:** small for us: bug fixes, among them resetting the connection when it closes inside a
  `TransactionScope`, which step 3.2 removes anyway.
- **Losses / risk:** it brings `Microsoft.Extensions.*` 11 into a .NET 10 app, which tech plan decision 21
  keeps on .NET 10 until moving to a new .NET major is decided.
- **Why it waits:** Npgsql's majors follow the .NET majors, so it belongs with the .NET 11 decision.
- **Revisit when:** the move to .NET 11 is decided, NuGet Audit flags Npgsql 10, or step 3.1's
  `dbup-postgresql` needs a newer Npgsql. Release notes: https://www.npgsql.org/doc/release-notes/11.0.html

## 3. Auto-queue match created outside the join transaction

- **What it is:** since step 3.3 (#52), joining a session (`AddPlayer` in `RankingPlayerAppService`) writes
  the participant and the queue entry in one transaction. In an `autoQueue` session that has started, the
  automatic match is then created right after that commit, in its own transaction, as the old event
  handler did.
- **Effect:** if creating that match fails, the player stays joined but the request returns 500. A retry
  of the join fails because the player is already in the session. Nothing is lost:
  `CreateGameUsingQueue` creates the match later.
- **Options seen:** create the match in the join transaction (atomic); or log the failure and return
  success, as post-commit event handlers do.
- **Decision (owner, 2026-12-17):** create the match in the join transaction. Scheduled as
  [plan step 3.5](plan-main-workflow.md); this entry closes when 3.5 is merged.
- **Extended (owner, 2026-12-17, option A on PR review):** the same fix for the two other use cases that created the
  automatic match after their own commit: starting an `autoQueue` session with queued players (`StartRanking`) and
  finishing a match, which puts both players back in the queue (`UpdateGame`).
- **Done in step 3.5:** `AddPlayer`, `StartRanking` and `UpdateGame` create their matches through
  `SessionQueueMatchmaker` inside their own transaction; a rule that blocks the match leaves the main change alone.
  `AutoQueueMatchTransactionTests` covers the failure and the single commit for each. No open question is left.
- **Closed:** step 3.5 (#59) merged on 2026-12-17.

## 4. Remove the `Microsoft.Bcl.Cryptography` pin

- **What it is:** `Microsoft.AspNetCore.Authentication.JwtBearer` (step 3.4a) depends on
  `Microsoft.IdentityModel.Tokens`, whose every version up to 8.25.0 pulls `Microsoft.Bcl.Cryptography`
  10.0.2, flagged high by GHSA-jhxf-6qff-p2jg (fixed in 10.0.16). NuGet Audit fails the restore, so step
  3.4a pins the transitive package to 10.0.16 (owner, 2026-12-17). Suppressing the advisory was rejected.
- **Why it waits:** no IdentityModel release with the fixed dependency exists yet.
- **Revisit when:** a `Microsoft.IdentityModel.Tokens` release depends on `Microsoft.Bcl.Cryptography`
  ≥ 10.0.16 (Dependabot or NuGet shows it).
- **How:** remove the `PackageVersion` and the `PackageReference` of the pin, then check that
  `dotnet restore` passes NuGet Audit and `dotnet list package --include-transitive` shows ≥ 10.0.16.
- **Stays on the 10.0 line (owner, 2026-12-18):** the project stays on .NET 10 LTS (tech plan decision 21), so the pin
  follows the latest 10.0.x patch. Dependabot ignores its major updates; its 11.0.1 pull request (#61) was closed.
  Moving to .NET 11 was checked on a throwaway copy and rejected: .NET 11 is STS with the same end of support as
  .NET 10 (2028-11-14), and `Microsoft.IdentityModel.Tokens` still pulls `Microsoft.Bcl.Cryptography` 10.0.2 there,
  so the pin would be needed anyway.

## 5. Unknown session id answers 500

- **What it is:** `GET /api/sessions/{id}` with an id that does not exist returns 500
  (`server.unexpected_error`) instead of 404. Found in step 3.4c (#57) and left as it was.
- **Why it waits:** the owner accepted 3.4c as it was (2026-12-17); sessions are rebuilt in phase 5.
- **Revisit when:** step 5.4 (sessions: create and join); a missing session should answer 404 with a
  catalog code.

## 6. Club-join and sport-link responses carry empty ids

- **What it is:** the responses of joining a club and of linking a sport return empty ids. Found in step
  3.4c (#57) and left as it was.
- **Why it waits:** the owner accepted 3.4c as it was (2026-12-17); club membership is rebuilt in step 5.1
  (R3 approval).
- **Revisit when:** step 5.1 (clubs).

## 7. Request body can choose the id of a new resource

- **What it is:** create endpoints still accept an id in the request body and use it for the new
  resource, instead of the server generating it. Found in step 3.4c (#57) and left as it was.
- **Risk:** a client can pick or collide with ids; with sign-in in place since 3.4c, only signed-in users
  can do it.
- **Why it waits:** the owner accepted 3.4c as it was (2026-12-17); the writes are rebuilt in phase 5.
- **Revisit when:** steps 5.1 (clubs) and 5.4 (sessions) rewrite the create endpoints; the server must
  generate every new id.

## 8. Clean code pass over the existing code

- **What it is:** repetition found on 2026-12-21, measured against [clean-code.md](clean-code.md). No behavior
  changes; each line below is a small pull request of its own.

| Where | What | Survives phase 5? |
|---|---|---|
| `DapperMapExtension` (439 lines) | The synchronous `CoreInsert` and `CoreUpdate` have no caller; adapters for five databases other than PostgreSQL | Yes |
| `AuditEntity` | 11 entities override `Disable`, 10 with the same two assignments (some also turn `IsActive` off): belongs in the base | Yes |
| Application services | 8 use cases check `Valid` on a `Notifiable` nobody adds to; `Notifiable` and `RequestResponse<T>` built by hand 46 times each | Partly: clubs, matches and sessions are rewritten |
| Constructors | 89 `private readonly` fields in 34 files, most of them replaceable by primary constructors | Partly |
| `Match` | `Winner`, `Loser`, `WinnerPoints` and `LoserPoints` repeat the same comparison four times | No: step 5.2 |
| `RankingAppService`, `RankingGameAppService`, `RankingPlayerAppService` | 8 to 11 dependencies each; `GetGames` exists in two of them | No: steps 5.4 to 5.6 |

- **Why it waits:** cleaning what phase 5 rewrites is work done twice. The first two rows are worth doing before it.
- **Revisit when:** the owner schedules it, with `/plan-delivery`.
