# Rank Up — Remodel Plan

Decisions made on 2026-12-14:

- **Approach:** evolve incrementally. The system keeps running at every step; current API contracts only change when needed and explicitly.
- **Persistence:** keep Dapper + hand-written SQL (PostgreSQL), following the conventions in [AGENTS.md](../AGENTS.md).
- **First step:** matches + per-sport rules, starting with table tennis.

Context: [briefing](briefing.md) · [current state](current-state.md)

## Phases

| Phase | Goal | Depends on |
|---|---|---|
| 1 | Per-sport scoring rules and matches scored by game | Definitions in "Phase 1 open questions" |
| 2 | Live point recording (real-time scoreboard via SignalR) | Phase 1 |
| 3 | Match results feeding the event standings | Phase 1 |
| 4 | Competition formats (beyond the "queue ranking") | Format definitions |
| 5 | Player ranking across competitions | Criteria definitions |
| 6 | Club and player location | Privacy definitions |
| — | Authentication | Provider definition; may come earlier if needed |

## Phase 1 — Matches + rules

### Today

- `TournamentGame` stores `TeamOneGamePoints` and `TeamTwoGamePoints`. The validation message says "games" (Portuguese "Jogos"), so the value seems to be **games won**, but the name suggests points: to be confirmed.
- The winner is whoever has the higher number; no sport rule is involved.
- `Sports` has no rules (there is a TODO asking for them).

### Proposal

1. **Rules as code, parameters as data.**
   - `IScoringRules` interface in the Sport domain: given the match state and the side that scored, returns the new state and whether the game/match is over.
   - `TableTennisScoringRules` implementation, parameterized by a `MatchFormat` (points to close a game, minimum lead, games to win the match).
   - Each sport defines a default format; a competition can override it (e.g. best of 5 in a tournament, best of 3 in a club ranking).
   - Sports without an implemented rule keep accepting only the final score, as today.
2. **Matches with games.**
   - New `TournamentGameSets` table (match, game number, points per side).
   - `TournamentGame` derives games won from its sets when a rule exists. Current columns stay for compatibility.
3. **Domain tests** for the rules (the test project is currently a scaffold): closing a game, win by 2, end of match, point after the match is over.

Nothing in this phase touches clubs, players or the ranking queue.

### Phase 1 open questions

These will not be assumed; values in parentheses are only the official reference rule, to be confirmed.

1. Default table tennis format: points per game (11), minimum lead (2), best of how many games (3, 5 or 7).
2. Store point-by-point history (enables undo and statistics) or only each game's score?
3. Are standalone matches, outside any event, in scope?
4. Do service tracking and side changes belong in phase 1?
5. Does `TeamOneGamePoints` currently mean games won or points?
6. Doubles: `TournamentTeam` currently points to a single player. Is doubles needed in phase 1?
