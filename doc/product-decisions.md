# Rank Up — Product Decisions

Collected in product interviews with the owner on 2026-12-14, completed the same day while planning the
build ([plan-main-workflow.md](plan-main-workflow.md)). Complements the [briefing](briefing.md);
items here override the "Open questions" in [current-state.md](current-state.md) when they conflict.
Behavior is specified in [spec-main-workflow.md](spec-main-workflow.md).

## Audience and market

- Primary users: **organizers and players equally**; the product must serve both from launch.
- Level of play: **clubs and federated competition** (not casual-first).
- Launch: **international** (multiple languages, currencies and time zones).
- Platform: **web + mobile** from the start.
- Revenue: **club subscription** and **paid event registration**.

## Sports

- Launch with **table tennis only**. Magic: The Gathering is out of scope (remove from seed/enum later).
- The structure must still support adding other sports.

## Accounts and access

- Sign-in with **email and password** at launch. Other sign-in methods are a future feature.
- **One account = one player profile.** Organizers are players too; visitors need an account.
- API errors are returned as **codes**; the apps translate them into the user's language
  (replaces the current Portuguese messages — a one-time contract change).
- Languages at launch: **Portuguese and English**. More languages are a future feature. The chosen
  language is **kept by the app on each device**, not in the account.
- Repeated wrong passwords **block sign-in for a while** (protection against password guessing).

## Clubs and players

- **Any user can create a club** and becomes its owner.
- Joining a club requires **club approval**; a player can belong to **several clubs**.
- "Member" and "club partner" (sócio) are the same thing.
- Club roles at launch: **owner**, **admin/organizer**, **member**. There is no separate referee role:
  the admin/organizer acts as referee.
- Members can have a **member price** for registrations (`MemberPrice` already exists).
- Club location: **address, converted to a map point that the club can adjust**.
- Each club has **one currency and one time zone**; prices and times are shown in them.
- Player discovery is **discovery only**: no challenges or chat; contact happens outside the app.
- Player location is **opt-in and approximate**: only the **distance, rounded to whole kilometers**, is
  shown ("less than 1 km" below that); no neighborhood; the exact point is never kept, only an
  approximate one, so a player's position cannot be worked out by searching from different places.

## Matches

- Format: official rules (games to 11, win by 2); **the organizer always chooses best of 3, 5 or 7**.
  There is no default format.
- At launch the result is entered **at the end of the match, as each game's score**
  (e.g. 11-7, 9-11, 11-5). Point-by-point live scoring (with undo) is a future feature, once a scoring
  device (mobile, ESP32 or tablet) exists.
- Score storage: the current match score fields always mean **games won**. A new **optional list of
  per-game scores** is added; when present, games won are computed from it and validated against the
  rules. Future point-by-point scoring feeds the same per-game list.
- Per-game scores are **mandatory in competitions** (needed for the ITTF points-ratio tie-break) and
  optional in Real-Time Ranking sessions and friendlies.
- A result entered by the **admin/organizer is final** (referee role). A result entered by a player
  needs **both players' confirmation**.
- **Corrections:** whoever entered the result can correct it until it is confirmed; a correction resets
  the confirmations.
- **Auto-confirmation** of unconfirmed, undisputed results: when the **session or event is closed**;
  for friendlies, **24 hours** after entry.
- **Disputes:** in sessions and competitions the **organizer decides**; a disputed **friendly is
  discarded**.
- **Friendly matches** outside events are allowed and count toward the **general ranking only**.
- Service tracking and side changes: **not at launch**.

## Real-Time Ranking session

A session of matches organized by a club, in which participants of any level join a queue to play.

- Who can join: **members play free; visitors pay** to join. Charging visitors requires the **club
  subscription**; without it the session is free for everyone.
- A visitor **plays right away**; the organizer marks the payment as made at any time, and the summary
  shows who has not paid.
- Queue entry: by arrival order, regardless of level; players can join while the session runs.
- Pairing: the first waiting player faces the **next waiting player in the queue**, but **never the
  opponent they have just played**, unless only two players are in the session (with three or more,
  the next one is pulled).
- After a match: the table is freed **immediately** and both players go to the **end of the queue,
  winner ahead of loser**. Confirmation happens in parallel and does not hold the queue.
- No-show: the organizer **skips** the player, who goes to the end of the queue. A **second no-show
  removes** the player from the session; to play again they must join again.
- Calling: **automatic or manual, chosen by the club per session**.
- Viewing a session (queue, tables, results, live) is **public**, e.g. on the club's TV; every action
  needs sign-in.
- Closing: summary of matches, wins and losses per player, sorted by **wins → win percentage →
  games balance**. A session **cannot be closed while a dispute is unresolved**.

## Competitions

- Organizers: **clubs only** at launch (federations are out of scope at launch).
- Launch formats: **groups + knockout** and the **Real-Time Ranking** session.
- Singles only at launch; **doubles later**.
- Groups + knockout: the **organizer sets group size and number of qualifiers**; seeding by
  **competition rating**: the top-rated players head the groups and the rest are placed in **snake
  order**; when players do not divide evenly, **some groups get one extra player**.
- Group tie-breaks follow **ITTF**: two players tied → **head-to-head**; three or more tied → only the
  matches among them count: **wins, then games ratio, then points ratio** (won ÷ lost).
- Knockout bracket: **standard crossing** (1A×2B, 1B×2A, …), group winners on opposite sides;
  players from the **same group never meet in the first knockout round**.
- When qualifiers are not a power of two, the **best group winners get byes**, ranked across groups by
  win percentage, then games balance, then points balance (as percentages, since groups may differ in
  size).
- **Third-place match:** the organizer chooses whether it is played.
- Registration: the organizer sets **opening and closing dates** and an **optional limit of places**.
  When full, players join a **waiting list** that moves up automatically when someone withdraws.
  Withdrawal is free until registration closes; after that it is a **walkover**. Refunds are handled
  offline by the club.
- **Walkover:** the absent player loses by all the games needed, 11-0 each (best of 3 = 2-0, best of 5
  = 3-0, best of 7 = 4-0). A walkover **does not change ratings**; it shows in both players' history as
  W.O. but **does not count** toward the 20 provisional matches.
- An **unresolved dispute** blocks generating the next phase that depends on it and closing the
  competition.
- Categories (age, gender, level): **later**.

## Ranking

- **Elo**, updated per confirmed match: initial rating **1500**, **K = 32** for the first **20**
  matches (provisional), **K = 16** after. The provisional count is **separate for each ranking**.
- Each player moves with **their own K**: when a provisional player beats an established one at equal
  ratings, the winner gains 16 and the loser loses 8 (not zero-sum).
- **Two rankings per sport:**
  - **Competition ranking:** competition matches only.
  - **General ranking:** competitions, Real-Time Ranking sessions and friendlies.
- Protection against rating manipulation through friendlies: **future feature**.

## Payments and subscription

- Club subscription unlocks **creating competitions** and **charging registrations**.
- In the MVP the subscription is a **flag the club owner turns on**; there is no billing, so in practice
  every club can use these features. Subscription billing is a future feature.
- Payment at launch is **offline only**: the organizer marks the registration as paid.
- The platform takes a **percentage fee** on registrations paid through the platform (applies once
  online payment exists).

## Future features

Explained, with suggestions and complexity, in [future-feature.md](future-feature.md):
subscription billing, point-by-point live scoring with undo, service tracking and side changes, protection against rating
manipulation, social sign-in, online payment and club payouts, platform fee percentage, multiple
currencies, additional languages, leaving or pausing a Real-Time Ranking session, categories,
federations and doubles.

## Still open

Nothing blocks the MVP. Open points of future features are listed in [future-feature.md](future-feature.md).
