# Rank Up — Business Map

Index of the business for whoever works on one context at a time, people or agents: which rules, which
code, and what is easy to get wrong. It is a pointer, not a source: the behavior is in
[spec-main-workflow.md](spec-main-workflow.md) and wins over this page.

Read one rule without opening the whole spec:

```bash
sed -n '/^### R21 /,/^##/p' doc/spec-main-workflow.md
```

The same works for a step (`/^### 5.1 /`) in `plan-main-workflow.md` and `checklist.md`, and for a decision
(`/^### 11\. /`) in `tech-plan.md`.

## The product in five lines

Clubs organize table tennis; players join clubs and play. A match comes from a **friendly**, a **Real-Time
Ranking session** (a queue that feeds the club's tables) or a **competition** (groups, then knockout). A
**confirmed** match moves the players' Elo ratings: **general** always, **competition** only for competition
matches. Everything is paid offline: the API only records who paid. A club subscription unlocks charging
and competitions.

## Contexts

In each project the code is in the folder with the context's name.

### Accounts and players — R1, R2, R7, R8
- One account is one player, created together. Table tennis is the only sport.
- Location is opt-in and stored already approximate; distance is shown in whole kilometers.
- Public responses never carry phone, email or other personal data.

### Clubs — R3, R4, R4a, R5, R6, R9; subscription flag of R27
- Roles: owner (roles and subscription), admin (members, sessions, competitions, payments, disputes, final
  results), member (takes part). Whoever creates the club is its owner.
- Joining is a request until an owner or admin approves it. A player can belong to several clubs.
- Currency and time zone are the club's: prices and times are read in them, instants are stored in UTC.

### Matches — R10 to R17, R12a
- Best of 3, 5 or 7, always chosen, never a default. A game is won at 11 or more with a 2-point lead, and the
  match stops when someone has the games needed.
- Each game's score is mandatory in competitions only; elsewhere "2–1" is enough.
- Entered by the organizer: final. By a player: pending until the other confirms; the author can correct it
  until then, which resets confirmations.
- Today `Match` (table `TournamentGames`) stores only the final score.

### Sessions — R18 to R26
- The queue follows arrival, never level. The first in line faces the next one who is not the opponent they
  just played; if only those two are there, they play again.
- Tables cap simultaneous matches. Calling is automatic or manual.
- When a match ends both go to the end, winner first. Skipped once: end of the queue. Twice: out.
- Anyone can watch live, signed in or not. Summary order: wins, win percentage, games balance.
- Changing the queue or the tables locks the session row (tech plan decision 11).
- Names: `RankingSession` → table `Tournaments`, `SessionParticipant` → `TournamentTeams`,
  `SessionQueueEntry` → `RankingQueues`. Pairing, queue return and summary order still differ from the spec
  (`current-state.md`, "Behavior that differs from the decisions").

### Competitions — R27 to R29a
- Subscribed clubs only; singles; groups, then knockout. Not built yet.
- Registration has a window, places and a waiting list that fills by itself while the window is open.
- Seeds by **competition** rating, the rest in snake order. Two tied: head to head. Three or more: only the
  matches among them (ITTF).
- No first-round knockout match between players of the same group; byes go to the best group winners.

### Ratings — R30, R31
- Elo from 1500. K is 32 in a player's first 20 matches of **that** ranking and 16 after; each player moves by
  their own K. Not built yet.

## What crosses contexts

| When | Also |
|---|---|
| A session match gets its result | The table frees and both players return to the queue at once, before the confirmation (R23); with automatic calling, the next match is called (R22) |
| A match is confirmed | Ratings change in the same transaction (tech plan decision 7): general always, competition only for competition matches (R30) |
| A session or competition match is disputed | The organizer decides (R16). It blocks closing the session (R26), the next phase and closing the competition (R29) |
| A friendly is disputed | It is discarded and counts for nothing (R16) |
| A session or event closes | Pending, undisputed results are confirmed (R15). A friendly is confirmed 24 hours after it was entered |
| A walkover is recorded | Every game 11–0; ratings and the count of 20 matches do not change (R29a) |
| A player withdraws after registration closed | Their remaining matches are walkovers (R28a) |
| A club has no subscription | No visitor price (R19), no registration fee (R28), no competitions (R27) |
