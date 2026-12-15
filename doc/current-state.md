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

## Open questions

1. **Second sport:** the seed and the `ECategory` enum include "Magic: The Gathering", but the briefing does not confirm it. Does the product cover only sports, or games too?
2. **Table tennis rules:** points per game, games per match (best of 3/5/7), win by 2, service changes; store point-by-point history or only the result.
3. **Competition formats:** which come first (round robin, knockout, groups + knockout, the current "queue ranking"); doubles.
4. **Ranking criteria:** wins, point balance, placement points, Elo; tie-breakers; scope (competition, club, global).
5. **Location and privacy:** precision of player location, consent, option to stay hidden.
6. **Club vs. venue:** are they different entities? Do clubs have admins and members with roles?
7. **Identity:** authentication provider and the relationship between user and `Players`.
