# API routes — old → new (step 3.4c)

The single contract break of tech plan decision 14, delivered by plan step 3.4c. Until step 3.4b the API used action
names (`/api/Club/CreateClub`); since 3.4c the routes are **REST resources**. This document maps every old route and
field to its replacement, for review and for adapting `rankingup-front` once, after the build plan (plan "Out of
scope").

## What changed for every endpoint

- **Sign-in:** every write (`POST`, `PUT`, `DELETE`) needs `Authorization: Bearer {token}` (the token from
  `POST /api/tokens`). Without a valid token, or with the token of an account that no longer exists, the answer is
  401 `auth.sign_in_required`. Only sign-up (`POST /api/accounts`) and sign-in (`POST /api/tokens`) are public writes.
- **Public reads:** every `GET` is public except `GET /api/me` (product decisions: viewing a session is public, live
  updates included). Live updates (SignalR, `/api/rankinghub`) stay public.
- **`UserId` comes from the token:** request bodies no longer carry `userId` (it is ignored when sent), and responses
  no longer show it.
- **Ids in the route:** the resource being changed is named by the route (`PUT /api/clubs/{id}`); the body's `id`, if
  sent, is ignored. A sub-resource takes its parent from the route (`POST /api/sessions/{id}/participants` has no
  `sessionId` in the body).
- **Created resources:** a `POST` that creates something answers **201** (it answered 200), with `Location` when the
  resource can be read on its own (`/api/clubs/{id}`, `/api/players/{id}`, `/api/sessions/{id}`) or where it is
  listed (participants, matches, club members).
- **Route ids are GUIDs:** a route id that is not a GUID matches no route (404 `request.route_not_found`).
- **No empty error bodies:** what the framework answers by itself also comes in the error envelope with a code:
  404 `request.route_not_found` (also for every old route below), 405 `request.method_not_allowed`, 413
  `request.body_too_large`, 415 `request.unsupported_media_type`, any other 4xx `request.invalid` (see
  [error-codes.md](error-codes.md)).

## Response types in OpenAPI

`/swagger/v1/swagger.json` declares the body of every response, so a client can generate its types:

- One resource: `{ success, data }`, where `data` is null when a read finds nothing. A list: `{ success, data: [] }`,
  never null. Delete, start, finish and live updates: 204, no body.
- Errors: `ErrorEnvelope` for 400 and 500, 401 on operations that need sign-in, 429 on sign-up and sign-in.
- View models are used by requests and responses, so `required` in them describes the request. A response always
  carries every property; a property that can be null is marked `nullable`.

## Fields

| Old | New | Where |
|---|---|---|
| `uuId` | `id` | Every response and request body (clubs, players, sports, sessions, participants, matches, the account of `/api/me`). |
| `userId` | — (from the token) | Every request body; removed from responses (players showed it). |
| `clubUUId` | `clubId` | Sessions, club sports, player clubs, player creation. |
| `sportUUId` | `sportId` | Club sports, player sports, player creation. |
| `sportsUUId` | `sportIds` | Club creation. |
| `playerUUId` | `playerId` | Session participants, player sports, membership requests. |
| `tournamentUUId` | `sessionId` | Session participants (responses; in requests it is the route's `{id}`). |
| `teamOneUUId`, `teamTwoUUId` | `teamOneId`, `teamTwoId` | Calling a match with two chosen participants. |
| `itensPerPage` | `itemsPerPage` | Session search (query string) and its page. |
| `totalItens` | `totalItems` | The page of the session search. |
| SignalR event `joinned` | `joined` | Sent to the caller of the hub method `JoinRanking`. |
| SignalR `rankingUpdate` `uuId` | `id` | What the update is about; `messageType`, `eventType`, `data` and `timestamp` are unchanged. |

`Notificacoes` (now `Notifications`) and the route parameter `TornamentId` were C# names only; they never reached the
JSON.

## Routes

**Sign-in** says whether the new route needs the token.

### Sports

| Old | New | Sign-in |
|---|---|---|
| `GET /api/Sport/GetAll` | `GET /api/sports` | no |
| `GET /api/Sport/GetSportById/{id}` | `GET /api/sports/{id}` | no |
| `GET /api/Club/GetInicialData` | `GET /api/sports` (the same list, directly in `data` instead of `data.sports`) | no |

### Clubs

| Old | New | Sign-in |
|---|---|---|
| `GET /api/Club/GetAll` | `GET /api/clubs` | no |
| `GET /api/Club/GetClub/{id}` | `GET /api/clubs/{id}` | no |
| `GET /api/Club/GetClubsBySport/{id}` | `GET /api/sports/{id}/clubs` | no |
| `POST /api/Club/CreateClub` | `POST /api/clubs` → 201 | yes |
| `PUT /api/Club/UpdateClub` (`uuId` in the body) | `PUT /api/clubs/{id}` | yes |
| `DELETE /api/Club/DisableClub/{id}` | `DELETE /api/clubs/{id}` | yes |
| `POST /api/Club/AddSport` (`clubUUId`, `sportUUId`) | `POST /api/clubs/{id}/sports` (`sportId`) → 201 | yes |
| `DELETE /api/Club/RemoveSport/{clubSportId}` | `DELETE /api/clubs/{id}/sports/{sportId}` (by the sport, not the link's id) | yes |

### Players and club members

| Old | New | Sign-in |
|---|---|---|
| `GET /api/Player/GetAll` | `GET /api/players` | no |
| `GET /api/Player/GetPlayer/{id}` | `GET /api/players/{id}` | no |
| `GET /api/Player/GetPlayersFromClub/{id}` | `GET /api/clubs/{id}/players` | no |
| `POST /api/Player/CreatePlayer` | `POST /api/players` → 201 | yes |
| `PUT /api/Player/UpdatePlayer` (`uuId` in the body) | `PUT /api/players/{id}` | yes |
| `POST /api/Player/AddSport` (`playerUUId`, `sportUUId`) | `POST /api/players/{id}/sports` (`sportId`) → 201 | yes |
| `DELETE /api/Player/RemoveSport/{playerSportId}` | `DELETE /api/players/{id}/sports/{sportId}` | yes |
| `POST /api/Player/AddClub` (`playerUUId`, `clubUUId`) | `POST /api/clubs/{id}/membership-requests` (`playerId`) → 201 | yes |
| `DELETE /api/Player/RemoveClub/{playerClubId}` | `DELETE /api/clubs/{id}/members/{playerId}` | yes |

A membership request still makes the player a member at once, as `AddClub` did; the club's approval (R3) arrives in
step 5.1 behind the same route.

### Ranking sessions

| Old | New | Sign-in |
|---|---|---|
| `GET /api/Ranking/GetAll` | `GET /api/sessions` | no |
| `POST /api/Ranking/GetByFilter` (filter in the body) | `GET /api/sessions/search?…` (the same fields in the query string, `itemsPerPage` instead of `itensPerPage`) | no |
| `GET /api/Ranking/GetRanking/{id}` | `GET /api/sessions/{id}` | no |
| `GET /api/Ranking/GetRankingsByClub/{id}` | `GET /api/clubs/{id}/sessions` | no |
| `GET /api/Ranking/GetPlayers/{id}` | `GET /api/sessions/{id}/participants` | no |
| `GET /api/Ranking/GetPlayersOnQueue/{id}` | `GET /api/sessions/{id}/queue` | no |
| `GET /api/Ranking/GetGames/{id}?isFinished=` | `GET /api/sessions/{id}/matches?isFinished=` | no |
| `GET /api/Ranking/GetGamesGoing/{id}` | `GET /api/sessions/{id}/matches?isFinished=false` | no |
| `GET /api/Ranking/GetRankingPlayers/{id}` | `GET /api/sessions/{id}/standings` | no |
| `POST /api/Ranking/CreateRanking` | `POST /api/sessions` → 201 | yes |
| `PUT /api/Ranking/UpdateRanking` (`uuId` in the body) | `PUT /api/sessions/{id}` | yes |
| `DELETE /api/Ranking/Delete/{id}` | `DELETE /api/sessions/{id}` | yes |
| `POST /api/Ranking/StartRanking/{id}` | `POST /api/sessions/{id}/start` | yes |
| `POST /api/Ranking/FinishRanking/{id}` | `POST /api/sessions/{id}/finish` | yes |
| `POST /api/Ranking/AddPlayer` (`playerUUId`, `tournamentUUId`) | `POST /api/sessions/{id}/participants` (`playerId`) → 201 | yes |
| `POST /api/Ranking/AddPlayerQuickly` (`tournamentUUId`, …) | `POST /api/sessions/{id}/quick-participants` (`name`, `phoneNumber`, `description`, `clubId`) → 201 | yes |
| `DELETE /api/Ranking/RemovePlayer/{participantId}` | `DELETE /api/sessions/{id}/participants/{participantId}` (a participant of another session → 400 `session.participant_not_found`) | yes |
| `POST /api/Ranking/CreateGame` (`tournamentUUId`, `teamOneUUId`, `teamTwoUUId`, …) | `POST /api/sessions/{id}/matches` (`teamOneId`, `teamTwoId`, …) → 201 | yes |
| `POST /api/Ranking/CreateGameUsingQueue/{TornamentId}` | `POST /api/sessions/{id}/matches/from-queue` → 201 | yes |
| `PUT /api/Ranking/UpdateGame` (`uuId` in the body) | `PUT /api/matches/{id}` | yes |
| `POST /api/RankingHub/Notify/{id}` | `POST /api/sessions/{id}/live-updates` | yes |

### Unchanged

| Route | Sign-in |
|---|---|
| `POST /api/accounts` (sign-up, step 3.4a; limited per client IP since 4.1a) | no |
| `POST /api/tokens` (sign-in, step 3.4a; limited per client IP since 4.1a) | no |
| `GET /api/me` (step 3.4a) | yes |
| SignalR hub `/api/rankinghub` (method `JoinRanking`, events `joined` and `rankingUpdate`) | no |
| `GET /health/live`, `GET /health/ready` (JSON `{ status, commit }` since step 4.1a) | no |
