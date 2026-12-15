# Rank Up — Product Decisions

Collected in a product interview with the owner on 2026-12-14. Complements the [briefing](briefing.md);
open items here override the "Open questions" in [current-state.md](current-state.md) when they conflict.

## Audience and market

- Primary users: **organizers and players equally**; the product must serve both from launch.
- Level of play: **clubs and federated competition** (not casual-first).
- Launch: **international** (multiple languages, currencies and time zones).
- Platform: **web + mobile** from the start.˜
- Revenue: **club subscription** and **paid event registration**.

## Sports

- Launch with **table tennis only**. Magic: The Gathering is out of scope (remove from seed/enum later).
- The structure must still support adding other sports.

## Matches

- Points are recorded live by **players themselves or a referee/umpire**.
- Format: official rules (games to 11, win by 2); **the organizer chooses best of 3, 5 or 7**.
- Corrections: **undo point** during the match; **both players confirm** the result at the end.
- **Friendly matches** outside events are allowed and **count toward the rating** (after confirmation).

## Competitions

- Organizers: **clubs and federations**.
- Launch formats: **groups + knockout** and the existing **queue ranking**.
- Singles only at launch; **doubles later**.
- Registration payment: **through the platform or offline** (organizer chooses; offline = mark as paid).

## Ranking

- **Rating system (Elo or similar)** updated per match.
- Scope: **one global ranking per sport** on the platform.

## Clubs and players

- Joining a club requires **club approval**; a player can belong to **several clubs**.
- Members can have a **member price** for registrations (`MemberPrice` already exists).
- Player discovery is **discovery only**: no challenges or chat; contact happens outside the app.
- Player location is **opt-in and approximate** (distance/neighborhood, never the exact point).

## Still open

1. Relationship with federations (tool for them, data integration, or reference only).
2. Rating details: initial rating, K-factor, provisional period, whether all event matches count equally.
3. Protection against rating manipulation via confirmed friendlies.
4. Categories (age, gender, level) inside competitions, since federated events use them.
5. Payment provider and currencies for international launch; organizer payouts and platform fee.
6. Club roles and permissions (owner, admin, referee) — not chosen yet.
7. Authentication provider and user ↔ player relationship.
8. Language of API messages (currently Portuguese) given the international launch.
