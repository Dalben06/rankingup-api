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
