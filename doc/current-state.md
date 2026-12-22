# Rank Up — Current API State vs. Briefing

Survey of the code in `Source/` as of 2026-12-18, after plan phase 2 (four projects), steps 3.1–3.5 and 4.1a. Compare with the
[briefing](briefing.md).

## Where the code lives

Four projects, one folder per context (Sports, Clubs, Players, Sessions, Matches):

- `RankingUp.Domain` — the domain base (`Entity`, `AggregateRoot`, `ValueObject`, `Notification` with code + args,
  `DomainEvent`), entities, repository interfaces, domain events and services, and one error catalog per context
  (`<Context>Errors`).
- `RankingUp.Application` — application services, view models, mappings (extension methods) and event handlers.
- `RankingUp.Infrastructure` — Dapper repositories and their SQL (`Persistence/`), the DbUp migrations and demo
  data (`Persistence/Migrations/`, applied by the API's `migrate` command since step 3.1), the unit of work
  (`UnitOfWork`: one connection per request and an explicit transaction per write use case, since step 3.2) and the
  domain event dispatch (`Messaging/MediatorHandler`: MediatR, after the commit, since step 3.3).
- `RankingUp.Api` — controllers, the SignalR hub (`Hubs/`), the error envelope and the request/server catalogs
  (`Errors/`) and the wiring (`Setup/`).

Entities have English names; the tables keep the old ones through `[Table]`: `RankingSession` → `Tournaments`,
`SessionParticipant` → `TournamentTeams`, `SessionQueueEntry` → `RankingQueues`, `Match` → `TournamentGames`.

## Implemented

| Area | What exists |
|---|---|
| Sports | Read-only (`GET /api/sports`, `GET /api/sports/{id}`). The `Sport` entity has only name and description, no rules. |
| Clubs | Full CRUD, club ↔ sport association, business hours and social links. |
| Players | CRUD and player ↔ clubs/sports association. |
| Accounts | Sign-up (name, email, password) creates the account and its player profile together; sign-in through ASP.NET Core Identity core with a Dapper store (lockout: 5 wrong passwords → 15 minutes; password ≥ 8 characters) returns our own HS256 JWT, valid 7 days; `GET /api/me` returns the account and its single player. Swagger has the "Authorize" button and declares the body of every response, errors included. |
| "Ranking" (event) | `RankingSession` with `IsRanking`: create, start, finish, register players, player queue with automatic queue (`AutoQueue`; joining a started session, starting one and finishing a match create the automatic match in their own transaction since step 3.5), concurrent match limit (`MatchSameTime`) and real-time updates via SignalR. |
| Matches | `Match` stores only the final score (`TeamOneGamePoints` / `TeamTwoGamePoints`). A tied match cannot be finished. |
| Standings | `SessionStandingsService` computes wins, losses and point balance, sorted by wins only. Scoped to a single event. |
| Proximity search | Events only (`TournamentFilter`: latitude, longitude and radius, computed in SQL). |
| Errors | Every refused request answers `{ success: false, errors: [{ code, args }] }` with codes from one catalog per context, never text (step 3.4b); the list for the apps is [error-codes.md](error-codes.md). What the framework answers by itself (unknown route, wrong method, a body that is not JSON) has a code too (step 3.4c). |
| Contract | REST resources (`/api/clubs`, `/api/sessions/{id}/participants`, …), ids as `id`/`<thing>Id`, the legacy names fixed (step 3.4c, map in [api-routes.md](api-routes.md)). Every write needs the token and takes the user from it, never from the body; every read except `GET /api/me` is public, SignalR included. |
| Deployment | On `main`, after every gate, CI publishes the image to GHCR tagged with the commit and `staging` (step 4.1a). `/health/live` and `/health/ready` answer `{ status, commit }`. Behind a reverse proxy, the client IP comes from a configured header (`ReverseProxy:*`); sign-up and sign-in are limited per client IP (`RateLimits:*`, 429 `request.too_many_requests`). Swagger is on everywhere but Production. |

## Planned, not implemented

- Point counting according to each sport's rules (sets/games, point by point).
- Championships with brackets: groups, knockout, round robin, fixture tables. `IsSingle` (singles/doubles) is marked "TODO create in DB".
- Player ranking accumulated across competitions.
- Nearby club discovery (`Clubs` has no latitude/longitude).
- Nearby player connection (`Players` has no location or preferences).

## Open questions — resolved

All questions raised in this survey were answered on 2026-12-14. Answers live in
[product-decisions.md](product-decisions.md); behavior in [spec-main-workflow.md](spec-main-workflow.md);
deferred items in [future-feature.md](future-feature.md).

| # | Question | Answer |
|---|---|---|
| 1 | Second sport | Table tennis only at launch; Magic: The Gathering out of scope. |
| 2 | Table tennis rules | Games to 11, win by 2; organizer always picks best of 3, 5 or 7. Result entered as each game's score at the end; point-by-point is a future feature. |
| 3 | Competition formats | Groups + knockout and Real-Time Ranking session; singles only (doubles later). |
| 4 | Ranking criteria | Elo (1500, K 32 → 16 after 20 matches); two rankings per sport: competition and general. |
| 5 | Location and privacy | Player location opt-in and approximate; club location by address + adjustable pin. |
| 6 | Club vs. venue, roles | Club roles: owner, admin/organizer, member. Any user can create a club. |
| 7 | Identity | Email and password; one account = one player. |

### Behavior that differs from the decisions

The current code works, but these points diverge from the spec and will change:

- **Queue return:** both players go to the end, player one before player two, ignoring the winner.
  Spec: winner ahead of loser (R23).
- **Pairing:** the first player faces whoever played them least. Spec: the next player in the queue,
  never the opponent just played (R21).
- **Standings:** sorted by wins only. Spec: wins → win percentage → games balance (R26).
- **Confirmation, disputes, walkover, visitor payment, no-show skip:** do not exist yet.
