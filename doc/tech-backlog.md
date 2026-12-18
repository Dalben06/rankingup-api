# Rank Up — Technical Backlog

Technical work deliberately left for later. Nothing here is scheduled or planned: an entry moves into
the [build plan](plan-main-workflow.md) only when the owner decides to do it. Each entry records why it
waits, what was checked and when to look at it again.

Related: [tech plan](tech-plan.md) · [future features](future-feature.md) (product).

## Summary

| # | Item | Risk of doing it | Gain today | Revisit when |
|---|---|---|---|---|
| 1 | Swashbuckle.AspNetCore 10 → 11 | Low | Medium | Before step 3.4 adds Swagger security, or a security advisory |
| 2 | Npgsql 10 → 11 | Low (technical), Medium (policy) | Low | The move to .NET 11 is decided, a security advisory, or step 3.1 needs it |
| 3 | Auto-queue match created outside the join transaction | Low | Low | Done in plan step 3.5; closes when it is merged |
| 4 | Remove the `Microsoft.Bcl.Cryptography` pin | Low | Low | `Microsoft.IdentityModel.Tokens` depends on `Microsoft.Bcl.Cryptography` ≥ 10.0.16 |

Both were reviewed on 2026-12-17 and deferred by the owner. Their Dependabot pull requests (#31, #34)
were closed, and `.github/dependabot.yml` ignores their major updates until the owner picks them up.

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
- **Done in step 3.5:** `AddPlayer` creates the match through `SessionQueueMatchmaker` inside its own transaction;
  `AutoQueueJoinTransactionTests` covers both paths.
- **Not covered by step 3.5 (question for the owner):** two other use cases still create automatic matches after
  their own commit, each in a further transaction: starting an `autoQueue` session that already has queued players
  (`StartRanking`), and finishing a match, which puts both players back in the queue (`UpdateGame`). If that match
  fails, the start or the score is kept and the request returns 500. The plan names only the join, so they were left
  as they are.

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
