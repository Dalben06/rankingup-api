# Rank Up — Main Workflow Spec

Behavior-only specification of Rank Up's main workflows, built from the [briefing](briefing.md) and the
[product decisions](product-decisions.md) of 2026-12-14. It describes what a person does and what they
see; it does not prescribe how it is built.

## How to read this

- Rules are numbered (`R1`, `R2`, …) and grouped by workflow.
- Each rule has acceptance criteria in **Given / When / Then** form.
- Each criterion has an **Example**: *You do* is what you type or click; *Screen shows* is what must
  appear, so it can be checked in the browser.
- Names, clubs and numbers in examples are illustrative. Screen wording is indicative and appears in
  the user's language (Portuguese or English at launch).
- Features left for later are explained in [future-feature.md](future-feature.md).
- Anything not backed by a decision is listed under [Open](#open), not turned into a rule.

---

## 1. Sports

### R1 — Table tennis is the only sport at launch

- **Given** the platform at launch
  **When** a person picks a sport anywhere (profile, club, session, competition, ranking)
  **Then** table tennis is the only option offered.
  - *You do:* open the sport selector when creating a club.
  - *Screen shows:* a single option, "Table tennis". No "Magic: The Gathering" or any other sport.

---

## 2. Accounts, clubs and players

### R2 — Sign up with email and password; one account is one player

- **Given** a person without an account
  **When** they sign up with name, email and password
  **Then** they get an account and a player profile together.
  - *You do:* "Sign up" → name `Ana` → email `ana@example.com` → password → "Create account".
  - *Screen shows:* Ana's player profile. No option to create a second player under the same account.
- **Given** a person who is not signed in
  **When** they try to join a queue, a club or a competition
  **Then** they are asked to sign in first.
  - *Screen shows:* "Sign in to continue".
- **Given** a signed-in user
  **When** they switch the language between Portuguese and English
  **Then** every screen and error message appears in the chosen language, and the app remembers the
  choice on that device.
  - *Screen shows:* "Entre para continuar" in Portuguese, "Sign in to continue" in English.
- **Given** a person who types a wrong password several times in a row
  **When** they try again, even with the right password
  **Then** sign-in is blocked for a while.
  - *Screen shows:* "Too many attempts — try again later".

### R3 — Joining a club requires the club's approval

- **Given** Ana is not a member of Riverside TT Club
  **When** she clicks "Join club"
  **Then** her request is pending and she is not a member yet.
  - *Screen shows:* "Request sent — waiting for club approval". The club's member list does not show
    Ana.
- **Given** Ana's request is pending
  **When** the club's owner or an admin approves it
  **Then** Ana becomes a member.
  - *You do:* as the club admin, open "Membership requests" and click "Approve" next to Ana.
  - *Screen shows:* Ana moves to "Members". Her profile lists Riverside TT Club under "My clubs".
- **Given** Ana's request is pending
  **When** the owner or an admin rejects it
  **Then** Ana is not a member.
  - *Screen shows (Ana):* "Your request to join Riverside TT Club was declined."

### R4 — A player can belong to several clubs

- **Given** Ana is a member of Riverside TT Club
  **When** Northside Club approves her request
  **Then** she is a member of both.
  - *Screen shows:* Ana's "My clubs" lists "Riverside TT Club" and "Northside Club".

### R4a — Any user can create a club and becomes its owner

- **Given** a signed-in user
  **When** they create a club
  **Then** the club exists right away, with no platform approval, and they are its owner.
  - *You do:* "New club" → name "Riverside TT Club" → address → "Create".
  - *Screen shows:* the club page with "Owner: Ana" and the "Roles" and "Subscription" options.

### R5 — Clubs have three roles: owner, admin/organizer, member

- **Given** a club
  **When** its people use it
  **Then** only the owner manages roles and the subscription; the owner and admins approve members,
  create sessions and competitions, mark payments, resolve disputes and enter final results; members
  only take part.
  - *You do:* as a member, open the club page.
  - *Screen shows:* no "New session", "Approve" or "Mark as paid" buttons. As an admin, those buttons
    appear; "Roles" and "Subscription" appear only for the owner.

### R6 — Members get the member price on registrations

- **Given** a registration with a regular price of 50 and a member price of 30, organized by Riverside
  TT Club
  **When** a member registers
  **Then** the member price applies; a non-member pays the regular price.
  - *Screen shows:* as Ana (member) "Price: 30 (member price)"; as Bruno (non-member) "Price: 50".

### R7 — Player location is opt-in and never exact

- **Given** Carla has not turned on "Show me to nearby players"
  **When** anyone searches for nearby players
  **Then** Carla never appears.
- **Given** Carla turned it on
  **When** another player finds her
  **Then** only an approximate distance is shown, rounded to whole kilometers; Rank Up never keeps
  her exact point, only an approximate one, so her position cannot be worked out by searching from
  different places.
  - *Screen shows:* "Carla — about 3 km away", or "Carla — less than 1 km away". No neighborhood,
    pin, address or coordinates.

### R8 — Player discovery is discovery only

- **Given** Ana finds Carla in nearby players
  **When** she opens Carla's card
  **Then** she sees name, sport, clubs and approximate distance, with no in-app contact.
  - *Screen shows:* no "Message", "Chat" or "Challenge" button.

### R9 — Clubs set their location by address and can adjust the pin; players find clubs nearby

- **Given** a club admin editing the club
  **When** they type the address
  **Then** the map shows a pin at that address, and the admin can drag it to the exact spot.
  - *You do:* type "100 River Street" → "Find on map" → drag the pin to the club's entrance → "Save".
  - *Screen shows:* the pin at the adjusted position after reloading the page.
- **Given** a club in São Paulo with currency BRL and time zone America/Sao_Paulo
  **When** anyone sees its sessions or registrations
  **Then** prices are in the club's currency and times in the club's time zone.
  - *Screen shows:* "Visitor fee: R$ 10", "Friday 19:00 (São Paulo time)".
- **Given** clubs at different distances from the user
  **When** the user opens "Clubs near me"
  **Then** nearby table tennis clubs are listed with their distance, closest first.
  - *Screen shows:* "Riverside TT Club — 1.2 km", "Northside Club — 4.8 km".

---

## 3. Matches

These rules apply to every table tennis match: friendlies, Real-Time Ranking sessions and
competitions.

### R10 — The format is always chosen: best of 3, 5 or 7

- **Given** an organizer creating a session or competition, or a player creating a friendly
  **When** they set the match format
  **Then** they must pick best of 3, 5 or 7; nothing is preselected.
  - *You do:* try to save without choosing a format.
  - *Screen shows:* "Choose the match format", and options "Best of 3", "Best of 5", "Best of 7".

### R11 — The result is entered at the end, as each game's score

- **Given** a best-of-5 match between Ana and Bruno that just ended
  **When** the result is entered game by game
  **Then** the system computes games won and the winner.
  - *You do:* "Enter result" → games `11-7`, `9-11`, `11-5`, `11-8` → "Save".
  - *Screen shows:* "Ana 3–1 Bruno (11-7, 9-11, 11-5, 11-8)".

### R12 — Game scores must follow the rules

- **Given** the result form
  **When** a game is not won at 11+ with a 2-point lead
  **Then** the result is rejected and the game is pointed out.
  - *You do:* enter `11-10` as a game.
  - *Screen shows:* "Game 1: a game is won by 2 points (e.g. 12-10)". `12-10` is accepted.
- **Given** a best-of-5 match
  **When** the games entered do not give one player exactly 3 wins
  **Then** the result is rejected.
  - *You do:* enter `11-7`, `11-5` and save.
  - *Screen shows:* "Best of 5: the winner needs 3 games".
  - *You do:* enter four games already won 3–0 after the third (`11-7`, `11-5`, `11-9`, `11-3`).
  - *Screen shows:* "The match ended after game 3".

### R12a — Per-game scores are mandatory in competitions

- **Given** a competition match
  **When** someone enters only games won (e.g. "3–1") without each game's score
  **Then** the result is rejected.
  - *Screen shows:* "Enter the score of each game".
- **Given** a Real-Time Ranking session match or a friendly
  **When** someone enters only games won
  **Then** the result is accepted.
  - *You do:* enter "2–1" in a best-of-3 session match.
  - *Screen shows:* "Ana 2–1 Bruno", without game scores.

### R13 — A result entered by the organizer is final; a player's needs both confirmations

- **Given** a match in a session or competition
  **When** an admin/organizer of the club enters the result
  **Then** it is final immediately.
  - *Screen shows:* status "Confirmed".
- **Given** a match result entered by Ana (a player)
  **When** only Ana has confirmed
  **Then** it is pending until Bruno confirms.
  - *Screen shows (Ana):* "Waiting for Bruno to confirm". After Bruno clicks "Confirm": "Confirmed".

### R14 — Whoever entered the result can correct it until it is confirmed

- **Given** Ana entered `11-7, 9-11, 11-5, 11-8` and Bruno has not confirmed
  **When** Ana edits game 4 to `11-9`
  **Then** the result is updated and any confirmations are reset.
  - *Screen shows:* "Ana 3–1 Bruno (…, 11-9)", status "Waiting for Bruno to confirm".
- **Given** a confirmed result, or a result entered by someone else
  **When** a player opens it
  **Then** there is no "Edit" option.

### R15 — Unconfirmed results are confirmed automatically

- **Given** a session or competition match pending confirmation and not disputed
  **When** the organizer closes the session or event
  **Then** the result is confirmed.
  - *Screen shows:* after "Close session", the match shows "Confirmed".
- **Given** a friendly pending confirmation and not disputed
  **When** 24 hours pass since it was entered
  **Then** the result is confirmed.

### R16 — Disputes: the organizer decides; disputed friendlies are discarded

- **Given** a session or competition match pending confirmation
  **When** Bruno clicks "Dispute"
  **Then** the match is marked disputed and the organizer decides the final result.
  - *Screen shows (organizer):* "Disputed: Ana vs Bruno" with "Keep result" and "Edit result".
- **Given** a friendly pending confirmation
  **When** Bruno clicks "Dispute"
  **Then** the friendly is discarded and counts for nothing.
  - *Screen shows:* "Friendly discarded"; ratings unchanged.

### R17 — Friendlies are allowed and count in the general ranking only

- **Given** Ana and Bruno outside any session or competition
  **When** they create a friendly, enter the result and it is confirmed
  **Then** it appears in their history as a friendly and changes the general ranking, not the
  competition ranking.
  - *Screen shows:* history entry tagged "Friendly"; ratings changed under "General ranking" and
    unchanged under "Competition ranking".

---

## 4. Real-Time Ranking session

A session of matches organized by a club, in which participants of any level join a queue to play.
Each player is called to face the next player in the queue. When a match ends, both return to the end
of the queue, the winner ahead of the loser. Participants keep joining, playing and returning to the
queue. When the organizer closes the session, each player's matches, wins and losses are shown.

### R18 — A club admin creates a session

- **Given** an admin of Riverside TT Club
  **When** they create a Real-Time Ranking session
  **Then** the session is open for players to join.
  - *You do:* "New session" → name "Friday Night Ranking" → format "Best of 3" → tables "2" →
    calling "Automatic" → visitor price "10" → "Create".
  - *Screen shows:* "Friday Night Ranking — Riverside TT Club — Open". Queue: "No players yet".

### R19 — Members join free; visitors pay, only in subscribed clubs

- **Given** an open session with a visitor price of 10
  **When** Ana (member) joins
  **Then** she enters the queue with nothing to pay.
  - *Screen shows:* "Ana" in the queue, no price shown to her.
- **Given** the same session
  **When** Bruno (not a member) joins
  **Then** he enters the queue right away, is told the price, and the organizer can mark him as paid
  at any time.
  - *Screen shows (Bruno):* "Visitor fee: 10 — pay the organizer", and Bruno in the queue.
    *Organizer:* Bruno's line with "Not paid" and "Mark as paid" → after clicking, "Paid".
- **Given** a club without a subscription
  **When** its admin creates a session
  **Then** there is no visitor price, and everyone joins free.
  - *Screen shows:* no "Visitor price" field; "Charging visitors is available with a club
    subscription".

### R20 — Players enter the end of the queue, regardless of level, even mid-session

- **Given** an open session
  **When** Ana, Bruno, Carla and Diego join in this order
  **Then** the queue follows arrival order only.
  - *Screen shows:* "1. Ana, 2. Bruno, 3. Carla, 4. Diego", whatever their ratings.
- **Given** a session with matches in progress
  **When** Eva joins
  **Then** she enters last and matches in progress are not affected.

### R21 — The first waiting player faces the next one, never the opponent they just played

- **Given** a free table and the queue "1. Ana, 2. Bruno, 3. Carla, 4. Diego", nobody has played yet
  **When** the next match is called
  **Then** Ana faces Bruno.
  - *Screen shows:* "Table 1: Ana vs Bruno". Queue: "1. Carla, 2. Diego".
- **Given** Ana just played Bruno and the queue is "1. Ana, 2. Bruno, 3. Carla"
  **When** the next match is called
  **Then** Ana faces Carla, and Bruno stays first in line.
  - *Screen shows:* "Table 1: Ana vs Carla". Queue: "1. Bruno".
- **Given** only Ana and Bruno are in the session
  **When** their match ends
  **Then** they are called against each other again.

### R22 — The club chooses automatic or manual calling; tables cap simultaneous matches

- **Given** a session with automatic calling and 2 tables
  **When** a table becomes free and at least two players can be paired
  **Then** the next match is called on that table without anyone clicking.
- **Given** 2 matches in progress on 2 tables
  **When** nothing finishes
  **Then** no new match is called.
  - *Screen shows:* "Table 1: Ana vs Bruno", "Table 2: Carla vs Diego", Eva "Waiting for a free table".
- **Given** a session with manual calling and a free table
  **When** the organizer clicks "Call next match"
  **Then** the next pair (per R21) is called.
  - *Screen shows:* before the click, "Table 1 — free"; after, "Table 1: Carla vs Diego".

### R23 — When a match ends, the table frees at once and both go to the end, winner first

- **Given** Ana beat Bruno on Table 1 and the queue is "1. Carla, 2. Diego"
  **When** the result is entered
  **Then** Table 1 is free immediately and the queue becomes "Carla, Diego, Ana, Bruno", even before
  the result is confirmed.
  - *Screen shows:* "Table 1 — free" (or the next match, with automatic calling). Queue
    "1. Carla, 2. Diego, 3. Ana, 4. Bruno". The match shows "Waiting for confirmation".

### R24 — No-show: skip once, remove on the second time

- **Given** Diego was called and did not show up
  **When** the organizer clicks "Skip" on Diego
  **Then** Diego goes to the end of the queue and the next player is called in his place.
  - *Screen shows:* Diego last in the queue with "Skipped 1×".
- **Given** Diego was already skipped once in this session
  **When** he is called again and the organizer clicks "Skip"
  **Then** Diego is removed from the session.
  - *Screen shows:* Diego is no longer in the queue. *On Diego's screen:* "You were removed from the
    session" and a "Join queue" button; joining puts him at the end like any newcomer.

### R25 — Everyone sees the session update live

- **Given** the session page open on several devices
  **When** a player joins, a match is called or a result is entered
  **Then** queue and tables update on all screens without reloading.
  - *You do:* open the session on a laptop and a phone; on the phone, join as Eva.
  - *Screen shows:* Eva appears in the laptop's queue within a few seconds.
- **Given** a person who is not signed in, e.g. the club's TV
  **When** they open the session page
  **Then** they see the queue, tables and results updating live, and any action asks them to sign in.
  - *Screen shows:* the live queue and tables; "Join queue" leads to "Sign in to continue".

### R26 — Closing the session shows the summary

- **Given** a session with entered results
  **When** the organizer clicks "Close session"
  **Then** no one can join, no matches are called, pending results are confirmed (R15), and a
  summary shows each participant's matches, wins and losses, sorted by wins, then win percentage,
  then games balance (games won minus games lost).
  - *Screen shows:* status "Closed" and

    | Player | Matches | Wins | Losses | Win % | Games balance |
    |---|---|---|---|---|---|
    | Ana | 4 | 3 | 1 | 75% | +4 |
    | Carla | 3 | 2 | 1 | 67% | +2 |
    | Diego | 2 | 1 | 1 | 50% | +1 |
    | Bruno | 4 | 1 | 3 | 25% | −3 |

  - Total wins always equal total losses. Visitors not marked as paid show "Not paid" next to their
    name.
- **Given** a session with a disputed match not yet resolved
  **When** the organizer clicks "Close session"
  **Then** the session stays open until the dispute is resolved.
  - *Screen shows:* "Resolve 1 disputed match before closing: Ana vs Bruno". After the organizer
    clicks "Keep result" or "Edit result", "Close session" works.
- **Given** two players with the same wins
  **Then** the higher win percentage ranks first; if equal too, the higher games balance.
- **Given** a player who joined but never played
  **Then** they appear with 0 matches, 0 wins, 0 losses.

---

## 5. Competitions (groups + knockout)

### R27 — Only subscribed clubs create competitions; singles only

- **Given** a club whose owner has not turned on the subscription
  **When** its admin tries to create a competition
  **Then** it is not allowed.
  - *Screen shows:* "Competitions are available with a club subscription".
- **Given** the club owner
  **When** they turn on "Subscription" in the club settings
  **Then** competitions and charging are unlocked immediately, with no payment step (MVP).
  - *Screen shows:* "Subscription: active"; "New competition" appears for admins.
- **Given** a subscribed club
  **When** its admin creates a competition
  **Then** the format is groups + knockout, singles.
  - *Screen shows:* no "Doubles" option.

### R28 — Registration fees: subscribed clubs only, paid offline

- **Given** a competition by a subscribed club with fee 50
  **When** Ana registers
  **Then** she is registered with payment pending until the organizer marks it paid.
  - *Screen shows (Ana):* "Registered — payment pending (pay the organizer)". *Organizer:* "Mark as
    paid" → "Paid".
- **Given** a club without a subscription
  **When** its admin sets a registration fee
  **Then** it is not allowed.
  - *Screen shows:* "Charging registrations is available with a club subscription".

### R28a — Registration window, places and waiting list

- **Given** a competition with registration from 1 March to 15 March
  **When** Ana tries to register on 28 February or on 16 March
  **Then** it is not allowed.
  - *Screen shows:* "Registration opens on 1 March" / "Registration closed on 15 March".
- **Given** a competition limited to 16 places, all taken
  **When** Gabi registers
  **Then** she goes to the waiting list.
  - *Screen shows (Gabi):* "Competition full — you are #1 on the waiting list".
- **Given** Gabi is #1 on the waiting list
  **When** a registered player withdraws before registration closes
  **Then** Gabi takes the place automatically.
  - *Screen shows (Gabi):* "A place opened — you are registered".
- **Given** registration has closed
  **When** a registered player withdraws
  **Then** their remaining matches are walkovers (R29a). Any refund is handled offline by the club.

### R29 — Groups set by the organizer, seeded by competition rating, then knockout

- **Given** registrations closed with 16 players
  **When** the organizer sets "groups of 4, 2 qualify" and generates the draw
  **Then** 4 groups are formed with the top competition-rated players spread across groups as seeds.
  - *Screen shows:* "Group A: Ana (1650), …", "Group B: Felipe (1620), …" — the 4 highest-rated
    players each head a different group.
- **Given** the seeds are placed
  **When** the remaining players are drawn
  **Then** they follow competition rating in snake order (A→D, then D→A, …); when the players do not
  divide evenly, some groups get one extra player.
  - *Screen shows:* the 5th to 8th rated players in groups D, C, B and A; with 18 players in groups
    of 4, groups of 5, 5, 4 and 4.
- **Given** a group where two players have the same wins
  **When** the group standings are shown
  **Then** they are separated by their head-to-head result.
  - *Screen shows:* Ana above Bruno, both 2 wins, because Ana beat Bruno.
- **Given** a group where three or more players have the same wins
  **When** the group standings are shown
  **Then** they are ordered by the matches among them only (ITTF): wins, then the ratio of games won
  to lost, then the ratio of points won to lost.
  - *Screen shows:* Ana, Bruno and Carla on 2 wins each, having beaten one another in a circle,
    ordered by their games ratio in those three matches.
- **Given** all group matches confirmed, with groups A–D and 2 qualifiers each
  **When** the organizer advances to the knockout
  **Then** the bracket uses standard crossing (1A×2B, 1B×2A, 1C×2D, 1D×2C), group winners are on
  opposite sides, and no first-round match is between players from the same group. The bracket runs
  until one champion remains.
  - *Screen shows:* "Quarterfinal: 1A Ana vs 2B Hugo", "1B Felipe vs 2A Bruno", … "Champion: Ana".
- **Given** a number of qualifiers that is not a power of two, e.g. 3 groups × 2 = 6
  **When** the organizer advances to the knockout
  **Then** the best group winners get byes to the next round, ranked across groups by win
  percentage, then games balance, then points balance (as percentages, since groups may differ in
  size); still no first-round match between players from the same group.
  - *Screen shows:* a bracket of 8 in which the two best group winners show "Bye".
- **Given** a competition reaching the semifinals
  **When** the organizer has turned on "Third-place match"
  **Then** the two semifinal losers play for third place; when it is off, there is no such match.
  - *Screen shows:* "Third place: Bruno vs Hugo" only when the option is on.
- **Given** a disputed match that is not resolved
  **When** the organizer tries to generate the next phase that depends on it, or to close the
  competition
  **Then** it is not allowed until the dispute is resolved.
  - *Screen shows:* "Resolve the disputed match Ana vs Bruno first".

### R29a — Walkover: the absent player loses by all the games needed

- **Given** a best-of-5 competition match where Bruno does not show up
  **When** the organizer records a walkover for Bruno
  **Then** Ana wins 3-0 with every game 11-0, and neither rating changes.
  - *Screen shows:* "Ana 3–0 Bruno (W.O.)"; both ratings unchanged. A best-of-3 walkover shows 2–0,
    a best-of-7 shows 4–0.
- **Given** a walkover
  **Then** it appears in both players' match history marked "W.O.", but does not count toward the
  20 matches that end a rating's provisional period.

---

## 6. Rankings

### R30 — Two rankings: competition and general

- **Given** a confirmed competition match
  **Then** both the competition ranking and the general ranking change.
- **Given** a confirmed Real-Time Ranking session match or friendly
  **Then** only the general ranking changes.
  - *You do:* open "Ranking — Table tennis" and switch between "Competition" and "General".
  - *Screen shows:* after Bruno beats Ana in a session, Bruno's general rating rises and his
    competition rating is unchanged.

### R31 — Elo rating starting at 1500, faster movement in the first 20 matches

- **Given** a new player
  **Then** both ratings start at 1500 and are marked provisional.
  - *Screen shows:* "1500 (provisional)".
- **Given** two players rated 1500 who are past their first 20 matches
  **When** one beats the other
  **Then** the winner gains 8 and the loser loses 8.
- **Given** the same situation but both still within their first 20 matches
  **Then** the winner gains 16 and the loser loses 16.
- **Given** two players rated 1500, one still within the first 20 matches and the other past them
  **When** the provisional player wins
  **Then** each moves by their own factor: the winner gains 16 and the loser loses 8.
- **Given** a match that is not confirmed or was discarded
  **Then** no rating changes.
- **Given** Ana has 25 confirmed session matches and no competition matches
  **When** she opens her ratings
  **Then** her general rating is no longer provisional, but her competition rating still is: each
  ranking counts its own matches.
  - *Screen shows:* "General: 1580", "Competition: 1500 (provisional)".

---

## Out of scope at launch

Explained, with suggestions and complexity, in [future-feature.md](future-feature.md):

- Any sport other than table tennis, including Magic: The Gathering.
- Point-by-point live scoring with undo, service tracking and side changes.
- Protection against rating manipulation through friendlies.
- Social sign-in.
- Online payment, club payouts, platform fee and multiple currencies.
- Languages other than Portuguese and English.
- Leaving or pausing a Real-Time Ranking session by the player.
- Categories, federations and doubles.
- Messaging, chat or challenges between players.
- Showing a player's exact location.

## Open

Nothing blocks the MVP. Open points of future features are in [future-feature.md](future-feature.md).
