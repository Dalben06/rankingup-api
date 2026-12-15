# Rank Up — Current API State vs. Briefing

Survey of the code in `Source/` as of 2026-12-14. Compare with the [briefing](briefing.md).

## Implemented

| Area | What exists |
|---|---|
| Sports | Read-only (`GetAll`, `GetSportById`). The `Sports` entity has only name and description, no rules. |
| Clubs | Full CRUD, club ↔ sport association, business hours and social links. |
| Players | CRUD and player ↔ clubs/sports association. |
| "Ranking" (event) | `Tournaments` with `IsRanking`: create, start, finish, register players, player queue with automatic queue (`AutoQueue`), concurrent match limit (`MatchSameTime`) and real-time updates via SignalR. |
| Matches | `TournamentGame` stores only the final score (`TeamOneGamePoints` / `TeamTwoGamePoints`). A tied match cannot be finished. |
| Standings | `RankingTeamDomainService` computes wins, losses and point balance, sorted by wins only. Scoped to a single event. |
| Proximity search | Events only (`TournamentFilter`: latitude, longitude and radius, computed in SQL). |

## Planned, not implemented

- Point counting according to each sport's rules (sets/games, point by point). `Sports` has a TODO about per-sport rules.
- Championships with brackets: groups, knockout, round robin, fixture tables. `IsSingle` (singles/doubles) is marked "TODO create in DB".
- Player ranking accumulated across competitions.
- Nearby club discovery (`Clubs` has no latitude/longitude).
- Nearby player connection (`Players` has no location or preferences).
- Authentication: Swagger declares JWT, but there is no middleware or `[Authorize]`; `UserId` comes in the request body.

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
