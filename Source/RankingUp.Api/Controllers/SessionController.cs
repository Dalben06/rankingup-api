using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RankingUp.Application.Matches.ViewModels;
using RankingUp.Application.Sessions;
using RankingUp.Application.Sessions.Services;
using RankingUp.Application.Sessions.ViewModels;
using RankingUp.Domain.Sessions;
using RankingUp.Domain.Sessions.Events;

namespace RankingUp.Api.Controllers
{
    /// <summary>
    /// Real-Time Ranking sessions: participants, queue, matches and standings. Viewing a session is public, live updates
    /// included; every action needs sign-in (product decisions, "Real-Time Ranking session").
    /// </summary>
    [Route("api/sessions")]
    public class SessionController : ApiController
    {
        private readonly IRankingAppService _rankingAppService;
        private readonly IRankingGameService _rankingGameAppService;
        private readonly IRankingPlayerService _rankingPlayerAppService;
        private readonly ISessionLiveUpdates _liveUpdates;

        public SessionController(IRankingAppService rankingAppService,
                                 IRankingGameService rankingGameService,
                                 IRankingPlayerService rankingPlayerService,
                                 ISessionLiveUpdates liveUpdates)
        {
            _rankingAppService = rankingAppService;
            _rankingGameAppService = rankingGameService;
            _rankingPlayerAppService = rankingPlayerService;
            _liveUpdates = liveUpdates;
        }

        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            return HttpResponse(await _rankingAppService.GetAllRankings());
        }

        /// <summary>Sessions by filter, one page at a time (e.g. near a point, or only finished ones).</summary>
        [AllowAnonymous]
        [HttpGet("search")]
        public async Task<IActionResult> Search([FromQuery] TournamentFilter filter)
        {
            return HttpResponse(await _rankingAppService.GetRankingByFilter(filter));
        }

        [AllowAnonymous]
        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetById(Guid id)
        {
            return HttpResponse(await _rankingAppService.GetRanking(id));
        }

        [AllowAnonymous]
        [HttpGet("{id:guid}/participants")]
        public async Task<IActionResult> GetParticipants(Guid id)
        {
            return HttpResponse(await _rankingPlayerAppService.GetPlayers(id));
        }

        [AllowAnonymous]
        [HttpGet("{id:guid}/queue")]
        public async Task<IActionResult> GetQueue(Guid id)
        {
            return HttpResponse(await _rankingPlayerAppService.GetPlayersOnQueue(id));
        }

        /// <summary>The session's matches; <c>isFinished=false</c> lists only the ones being played.</summary>
        [AllowAnonymous]
        [HttpGet("{id:guid}/matches")]
        public async Task<IActionResult> GetMatches(Guid id, bool? isFinished)
        {
            return HttpResponse(await _rankingGameAppService.GetGames(id, isFinished));
        }

        [AllowAnonymous]
        [HttpGet("{id:guid}/standings")]
        public async Task<IActionResult> GetStandings(Guid id)
        {
            return HttpResponse(await _rankingGameAppService.GetRankingPlayers(id));
        }

        [HttpPost]
        public Task<IActionResult> Create(RankingDetailViewModel model) => AsSignedInUser(async userId =>
        {
            model.UserId = userId;
            var result = await _rankingAppService.CreateRanking(model);
            return CreatedResponse($"/api/sessions/{result.Model?.Id}", result);
        });

        [HttpPut("{id:guid}")]
        public Task<IActionResult> Update(Guid id, RankingDetailViewModel model) => AsSignedInUser(async userId =>
        {
            model.Id = id;
            model.UserId = userId;
            return HttpResponse(await _rankingAppService.UpdateRanking(model));
        });

        [HttpDelete("{id:guid}")]
        public Task<IActionResult> Delete(Guid id)
            => AsSignedInUser(async userId => HttpResponse(await _rankingAppService.RemoveRanking(id, userId)));

        [HttpPost("{id:guid}/start")]
        public Task<IActionResult> Start(Guid id)
            => AsSignedInUser(async userId => HttpResponse(await _rankingAppService.StartRanking(id, userId)));

        [HttpPost("{id:guid}/finish")]
        public Task<IActionResult> Finish(Guid id)
            => AsSignedInUser(async userId => HttpResponse(await _rankingAppService.EndRanking(id, userId)));

        /// <summary>Adds a player to the session and to the end of its queue.</summary>
        [HttpPost("{id:guid}/participants")]
        public Task<IActionResult> AddParticipant(Guid id, RankingPlayerViewModel model) => AsSignedInUser(async userId =>
        {
            model.SessionId = id;
            model.UserId = userId;
            return CreatedResponse($"/api/sessions/{id}/participants", await _rankingPlayerAppService.AddPlayer(model));
        });

        /// <summary>Adds a player found by phone number, creating the player first when there is none.</summary>
        [HttpPost("{id:guid}/quick-participants")]
        public Task<IActionResult> AddQuickParticipant(Guid id, RankingAddPlayerQuicklyViewModel model) => AsSignedInUser(async userId =>
        {
            model.SessionId = id;
            model.UserId = userId;
            return CreatedResponse($"/api/sessions/{id}/participants", await _rankingPlayerAppService.AddPlayerQuickly(model));
        });

        [HttpDelete("{id:guid}/participants/{participantId:guid}")]
        public Task<IActionResult> RemoveParticipant(Guid id, Guid participantId)
            => AsSignedInUser(async userId => HttpResponse(await _rankingPlayerAppService.RemovePlayer(id, participantId, userId)));

        /// <summary>Calls a match between two chosen participants.</summary>
        [HttpPost("{id:guid}/matches")]
        public Task<IActionResult> CreateMatch(Guid id, RankingCreateGameViewModel model) => AsSignedInUser(async userId =>
        {
            model.SessionId = id;
            model.UserId = userId;
            return CreatedResponse($"/api/sessions/{id}/matches", await _rankingGameAppService.CreateGame(model));
        });

        /// <summary>Calls the next match from the queue.</summary>
        [HttpPost("{id:guid}/matches/from-queue")]
        public Task<IActionResult> CreateMatchFromQueue(Guid id) => AsSignedInUser(async userId =>
            CreatedResponse($"/api/sessions/{id}/matches", await _rankingGameAppService.CreateGameUsingQueue(id, userId)));

        /// <summary>Sends an update to everyone watching the session live (SignalR event <c>rankingUpdate</c>).</summary>
        [HttpPost("{id:guid}/live-updates")]
        public Task<IActionResult> SendLiveUpdate(Guid id, RankingUpdateSignalr model) => AsSignedInUser(async _ =>
        {
            await _liveUpdates.SendAsync(id, model);
            return NoContent();
        });
    }
}
