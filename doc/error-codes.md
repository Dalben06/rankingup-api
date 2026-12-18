# Error codes

The API never sends error text (R2, tech plan decisions 13 and 15): a refused request answers with the error
envelope, each error a code from one catalog per context plus its variable values in `args`. The apps translate the
codes into the user's language. This list is the one they translate; `ErrorCatalogTests` (in
`Test/RankingUp.Architecture.Tests`) fails when it and the catalogs drift apart.

```json
{ "success": false, "errors": [{ "code": "account.password_too_short", "args": { "min": 8 } }] }
```

- Format: `context.rule_snake_case`; the context is the catalog's (`AccountErrors` → `account`).
- `args` is always an object, empty when the code has no variable values.
- Status: 400 for every code except `auth.sign_in_required` (401), `server.unexpected_error` (500) and the `request.*`
  codes the framework answers by itself, which keep their status: `request.route_not_found` (404),
  `request.method_not_allowed` (405), `request.body_too_large` (413), `request.unsupported_media_type` (415),
  `request.too_many_requests` (429) and `request.invalid` (the status it came with). No error response has an empty body (step 3.4c).
- Catalogs: `Source/RankingUp.Domain/<Context>/<Context>Errors.cs`; `RequestErrors` and `ServerErrors` in
  `Source/RankingUp.Api/Errors`. Shape validation (DataAnnotations) uses the catalog code as the attribute's
  `ErrorMessage`. Field length limits are fixed, so they are written here instead of sent in `args`.

## account — sign-up and the account (`AccountErrors`)

| Code | Args | When |
|---|---|---|
| `account.name_required` | | Sign-up without a name. |
| `account.name_too_long` | | Name longer than 50 characters. |
| `account.email_required` | | Sign-up without an email. |
| `account.email_too_long` | | Email longer than 256 characters. |
| `account.email_invalid` | | The email is not a valid address. |
| `account.email_already_used` | | Another account already uses this email (case does not matter). |
| `account.password_required` | | Sign-up without a password. |
| `account.password_too_short` | `min` | Password shorter than `min` (8) characters. |
| `account.not_created` | | The account could not be created for another reason. |

## auth — sign-in and the token (`AuthErrors`)

| Code | Args | When |
|---|---|---|
| `auth.email_required` | | Sign-in without an email. |
| `auth.password_required` | | Sign-in without a password. |
| `auth.invalid_credentials` | | Unknown email or wrong password. |
| `auth.locked_out` | | 5 wrong passwords in a row: sign-in is blocked for 15 minutes, even with the right password. |
| `auth.sign_in_required` | | 401: the endpoint needs a valid token and the request has none (or an invalid one). |

## club — clubs (`ClubErrors`)

| Code | Args | When |
|---|---|---|
| `club.not_found` | | The club does not exist. |
| `club.required` | | The request does not say which club. |
| `club.sport_already_added` | | The club already offers this sport. |
| `club.sport_not_added` | | The club does not offer this sport. |
| `club.sport_required` | | The request does not say which sport. |
| `club.name_required` | | Club without a name. |
| `club.name_too_long` | | Name longer than 100 characters. |
| `club.description_too_long` | | Description longer than 200 characters. |
| `club.address_required` | | Club without an address. |
| `club.address_too_long` | | Address longer than 100 characters. |
| `club.address_number_required` | | Club without an address number. |
| `club.address_number_too_long` | | Address number longer than 10 characters. |
| `club.address_complement_too_long` | | Address complement longer than 100 characters. |
| `club.address_district_too_long` | | District longer than 100 characters. |
| `club.city_too_long` | | City longer than 50 characters. |
| `club.state_required` | | Club without a state. |
| `club.state_too_long` | | State longer than 50 characters. |
| `club.country_required` | | Club without a country. |
| `club.country_too_long` | | Country longer than 50 characters. |
| `club.postal_code_required` | | Club without a postal code. |
| `club.postal_code_too_long` | | Postal code longer than 30 characters. |
| `club.phone_too_long` | | Phone longer than 50 characters. |
| `club.business_hour_start_required` | | Club without an opening time. |
| `club.business_hour_end_required` | | Club without a closing time. |
| `club.facebook_url_too_long` | | Facebook link longer than 100 characters. |
| `club.instagram_url_too_long` | | Instagram link longer than 100 characters. |
| `club.twitter_url_too_long` | | Twitter link longer than 100 characters. |
| `club.email_too_long` | | Email longer than 200 characters. |

## match — matches (`MatchErrors`)

| Code | Args | When |
|---|---|---|
| `match.not_found` | | The match does not exist. |
| `match.session_not_found` | | The match's session does not exist. |
| `match.session_required` | | The request does not say which session. |
| `match.team_one_not_found` | | The first side does not exist. |
| `match.team_one_required` | | The request does not say the first side. |
| `match.team_two_not_found` | | The second side does not exist. |
| `match.team_two_required` | | The request does not say the second side. |
| `match.same_team_on_both_sides` | | Both sides are the same participant. |
| `match.team_not_in_session` | | A side does not belong to the session. |
| `match.team_one_points_required` | | The request has no score for the first side. |
| `match.team_two_points_required` | | The request has no score for the second side. |
| `match.finished_required` | | The request does not say whether the match is finished. |
| `match.finished_with_tied_score` | | A match cannot finish with a tied score. |

## player — players (`PlayerErrors`)

| Code | Args | When |
|---|---|---|
| `player.not_found` | | The player does not exist. |
| `player.required` | | The request does not say which player. |
| `player.sport_already_added` | | The player already has this sport. |
| `player.sport_not_added` | | The player does not have this sport. |
| `player.sport_required` | | The request does not say which sport. |
| `player.club_already_joined` | | The player is already a member of this club. |
| `player.club_not_joined` | | The player is not a member of this club. |
| `player.club_required` | | The request does not say which club. |
| `player.name_required` | | Player without a name. |
| `player.name_too_long` | | Name longer than 50 characters. |
| `player.description_required` | | Player without a description (profile update). |
| `player.description_too_long` | | Description longer than 100 characters. |
| `player.phone_required` | | Player without a phone. |
| `player.phone_too_long` | | Phone longer than 20 characters. |

## session — ranking sessions (`SessionErrors`)

| Code | Args | When |
|---|---|---|
| `session.not_found` | | The session does not exist. |
| `session.required` | | The request does not say which session. |
| `session.already_finished` | | The session is already finished. |
| `session.inactive` | | The session is inactive. |
| `session.matches_in_progress` | | The session cannot finish while matches are in progress. |
| `session.club_members_only` | | Only members of the club can join this session. |
| `session.player_already_joined` | | The player has already joined the session. |
| `session.player_required` | | The request does not say which player. |
| `session.participant_not_found` | | The participant is not in the session. |
| `session.player_in_match_in_progress` | | A player in a match in progress cannot be removed. |
| `session.not_enough_players_in_queue` | | The queue has fewer than two players. |
| `session.not_enough_distinct_players_in_queue` | | The queue does not have two different participants. |
| `session.simultaneous_matches_limit_reached` | | The session already has its maximum of matches at the same time. |
| `session.name_required` | | Session without a name. |
| `session.name_too_long` | | Name longer than 100 characters. |
| `session.description_required` | | Session without a description. |
| `session.description_too_long` | | Description longer than 250 characters. |
| `session.same_information_club_required` | | The request does not say whether the session uses the club's details. |
| `session.email_too_long` | | Email longer than 200 characters. |
| `session.event_date_required` | | Session without a date. |
| `session.event_hour_start_required` | | Session without a start time. |
| `session.event_hour_end_required` | | Session without an end time. |
| `session.club_required` | | The request does not say which club. |
| `session.only_club_members_required` | | The request does not say whether only club members may join. |
| `session.price_required` | | Session without a price. |
| `session.member_price_required` | | Session without a member price. |
| `session.match_same_time_required` | | Session without its number of matches at the same time. |
| `session.address_invalid` | `max` | Address missing or longer than `max` characters. |
| `session.address_number_invalid` | `max` | Address number missing or longer than `max` characters. |
| `session.state_invalid` | `max` | State missing or longer than `max` characters. |
| `session.country_invalid` | `max` | Country missing or longer than `max` characters. |
| `session.phone_invalid` | `max` | Phone missing or longer than `max` characters. |
| `session.postal_code_invalid` | `max` | Postal code missing or longer than `max` characters. |

## sport — sports (`SportErrors`)

| Code | Args | When |
|---|---|---|
| `sport.not_found` | | The sport does not exist. |
| `sport.name_required` | | Sport without a name. |
| `sport.name_too_long` | | Name longer than 50 characters. |
| `sport.description_required` | | Sport without a description. |
| `sport.description_too_long` | | Description longer than 50 characters. |

## request — requests the API could not read (`RequestErrors`)

| Code | Args | When |
|---|---|---|
| `request.field_invalid` | `field` | A field or the body could not be read (malformed JSON, a value of the wrong type); `field` is its path. |
| `request.route_not_found` | | 404: no endpoint has this route (e.g. an old action-name route removed in step 3.4c). |
| `request.method_not_allowed` | | 405: the route exists, but not for this HTTP method. |
| `request.body_too_large` | | 413: the body is larger than the server accepts. |
| `request.unsupported_media_type` | | 415: the body is not JSON (wrong or missing `Content-Type`). |
| `request.too_many_requests` | | 429: too many sign-ups or sign-ins from this client IP; try again later (step 4.1a). |
| `request.invalid` | | Any other refusal the framework answers by itself (another 4xx, e.g. a request the server cannot read). |

## server — failures that are not the client's (`ServerErrors`)

| Code | Args | When |
|---|---|---|
| `server.unexpected_error` | | 500 (or another 5xx the framework answers by itself): something failed on the server; no details are sent. |
