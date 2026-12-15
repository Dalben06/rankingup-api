# Rank Up — Future Features

Features deliberately left out of the MVP, decided with the owner on 2026-12-14. Each entry explains
what it is, why it waits, how the MVP covers the gap meanwhile, the suggested approach and its
complexity (**Low**, **Medium**, **High**). Suggestions are not decisions: each one must be confirmed
before it is specified.

Related: [product decisions](product-decisions.md) · [main workflow spec](spec-main-workflow.md).

## Summary

| # | Feature | Complexity | Depends on |
|---|---|---|---|
| 1 | Point-by-point live scoring with undo | High | A scoring device |
| 2 | Service tracking and side changes | Medium | 1 |
| 3 | Protection against rating manipulation | Medium | — |
| 4 | Social sign-in | Medium | — |
| 5 | Online payment and club payouts | High | — |
| 6 | Platform fee | Low | 5 |
| 7 | Multiple currencies and conversion | Medium | 5 |
| 8 | Additional languages | Low (per language) | — |
| 9 | Leave or pause a Real-Time Ranking session | Low / Medium | — |
| 10 | Categories in competitions | Medium | — |
| 11 | Federations | High | 10 |
| 12 | Doubles | High | — |
| 13 | Subscription billing | Medium | 5 |

---

## 1. Point-by-point live scoring with undo

**What:** whoever scores the match (a player or the organizer) taps "+1" for the side that won each
point; the score updates live for everyone watching, and the last points can be undone.

**Why later:** there is no scoring device at launch (phone at the table, ESP32 scoreboard or tablet).
Asking players to tap every point on their own phone during play is not practical.

**Meanwhile (MVP):** each game's score is typed at the end of the match (R11, R12).

**Suggestion:** record each point in order and derive the game scores from it, so the per-game score
list the MVP already uses keeps working for everyone reading results. Allow undo of several points
until the match is confirmed. Start with a web scoring screen for a tablet at the table; an ESP32
scoreboard can use the same feed later.

**Complexity:** High — live sync between devices, offline tolerance at the table, a new screen, and a
hardware option.

## 2. Service tracking and side changes

**What:** the screen shows who serves (two serves each, alternating one each from 10–10) and when
players change ends (after each game and at 5 points in the deciding game).

**Why later:** it only makes sense with point-by-point scoring (feature 1).

**Meanwhile (MVP):** players and umpires follow the rules themselves.

**Suggestion:** compute it from the point history and the first server chosen at the start of the
match; nothing is typed by hand.

**Complexity:** Medium.

## 3. Protection against rating manipulation

**What:** stop two players from inflating each other's rating with arranged friendlies.

**Why later:** risk is low while the user base is small, and only the general ranking is exposed
(friendlies never touch the competition ranking).

**Meanwhile (MVP):** friendlies count only in the general ranking; a disputed friendly is discarded.

**Suggestion, in order of effort:**
1. Only the first N matches per week against the same opponent change the rating.
2. Weekly cap on rating points gained from friendlies.
3. Flag suspicious patterns (many matches between the same pair, alternating wins) for manual review,
   without blocking.

**Complexity:** Medium.

## 4. Social sign-in

**What:** sign in with Google, Apple and similar.

**Why later:** email and password are enough to launch.

**Meanwhile (MVP):** email and password (R2).

**Suggestion:** Google and Apple together. Apple's App Store requires "Sign in with Apple" when an app
offers other social sign-in. Link the social identity to the existing account by email, so one
account stays one player.

**Complexity:** Medium.

## 5. Online payment and club payouts

**What:** players pay registrations and visitor fees in the app; the money goes to the club, minus
fees.

**Why later:** it needs a payment provider, the club's banking details, refunds, and tax and legal
rules in each country.

**Meanwhile (MVP):** payment is offline; the organizer marks each registration as paid (R19, R28).

**Suggestion:** a marketplace payment provider that splits each payment between the club and the
platform and pays the club out directly, so the platform never holds club money. Keep offline payment
as an option per event. Define refund rules (withdrawal, cancelled event) before building.

**Complexity:** High.

## 6. Platform fee

**What:** a percentage of each registration paid through the platform.

**Why later:** with offline payment there is nothing for the platform to collect.

**Suggestion:** one configurable percentage, shown to the club before it enables online payment, with
the possibility of a different rate per subscription plan later.

**Complexity:** Low (once feature 5 exists).

## 7. Multiple currencies and conversion

**What:** show prices in the player's currency and handle clubs in different countries.

**Why later:** with offline payment no money moves through the platform.

**Meanwhile (MVP):** each club has one currency and one time zone; prices and times are shown in them.

**Suggestion:** keep charging in the club's currency even with online payment; show an approximate
conversion only as information.

**Complexity:** Medium.

## 8. Additional languages

**What:** languages beyond Portuguese and English, the launch languages.

**Why later:** the MVP already returns error codes that the apps translate; adding a language is only
translation work and changes no behavior.

**Suggestion:** add languages following where clubs sign up; Spanish is a natural next one for table
tennis communities in Latin America and Europe.

**Complexity:** Low per language.

## 9. Leave or pause a Real-Time Ranking session

**What:** a player leaves the session (keeping the results they already have), or pauses to rest and
is not called until they come back.

**Why later:** the no-show rule already handles a player who left (R24): skipped once, removed on the
second time.

**Suggestion:**
- **Leave** (Low): a "Leave session" button; the player leaves the queue, results stay in the summary.
- **Pause** (Medium): the player stays in the session but is skipped by calling; on return they go to
  the end of the queue. Limit pause time or count, so it is not used to dodge opponents.

**Complexity:** Low (leave) / Medium (pause).

## 10. Categories in competitions

**What:** age, gender and level categories (e.g. U15, Women, Level B) with eligibility rules.

**Why later:** there are no category rules defined yet.

**Meanwhile (MVP):** competitions have no categories; an organizer who needs them can create one
competition per category.

**Suggestion:** a competition holds one or more categories; each category has optional eligibility
(age range on a date, gender, rating range) and runs its own groups and knockout. Level categories
can use the competition rating.

**Complexity:** Medium.

## 11. Federations

**What:** federations as organizers, and/or data exchange with their systems (official ratings,
affiliation numbers, sanctioned events).

**Why later:** depends on agreements with each federation and on categories (feature 10), which
federated events always use.

**Suggestion:** first step, a federation acts as an organizer like a club (Medium). Integration with
official ratings and affiliation only when a federation agrees to it, one at a time (High).

**Complexity:** High.

## 12. Doubles

**What:** matches between pairs, in competitions and possibly in Real-Time Ranking sessions.

**Why later:** it changes registration (pairs), pairing in the queue, results and ratings (individual
vs. pair rating).

**Suggestion:** start with doubles in competitions only, with pairs registered together; each player's
individual rating moves using the average rating of each pair. Leave doubles in Real-Time Ranking
sessions for afterwards.

**Complexity:** High.

## 13. Subscription billing

**What:** clubs pay the subscription in the platform (plans, price, renewal, trial), and the
subscription is turned off when unpaid.

**Why later:** there is no online payment at launch (feature 5).

**Meanwhile (MVP):** the subscription is a flag the club owner turns on; every club can use
competitions and charging.

**Suggestion:** recurring billing through the same payment provider as feature 5, with a free trial
period. When it arrives, clubs that turned the flag on during the MVP need a migration rule (e.g. a
grace period before billing starts).

**Complexity:** Medium.
