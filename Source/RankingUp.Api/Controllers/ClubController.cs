using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RankingUp.Application.Clubs.Services;
using RankingUp.Application.Clubs.ViewModels;
using RankingUp.Application.Players.Services;
using RankingUp.Application.Players.ViewModels;
using RankingUp.Application.Sessions.Services;

namespace RankingUp.Api.Controllers
{
    /// <summary>Clubs, the sports they offer and their members. Reads are public; every write needs sign-in.</summary>
    [Route("api/clubs")]
    public class ClubController : ApiController
    {
        private readonly IClubAppService _clubAppService;
        private readonly IPlayerAppService _playerAppService;
        private readonly IRankingAppService _rankingAppService;

        public ClubController(IClubAppService clubAppService, IPlayerAppService playerAppService, IRankingAppService rankingAppService)
        {
            _clubAppService = clubAppService;
            _playerAppService = playerAppService;
            _rankingAppService = rankingAppService;
        }

        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            return HttpResponse(await _clubAppService.GetAll());
        }

        [AllowAnonymous]
        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetById(Guid id)
        {
            return HttpResponse(await _clubAppService.GetClubById(id));
        }

        [AllowAnonymous]
        [HttpGet("{id:guid}/players")]
        public async Task<IActionResult> GetPlayers(Guid id)
        {
            return HttpResponse(await _playerAppService.GetPlayersFromClubId(id));
        }

        [AllowAnonymous]
        [HttpGet("{id:guid}/sessions")]
        public async Task<IActionResult> GetSessions(Guid id)
        {
            return HttpResponse(await _rankingAppService.GetRankingsByClub(id));
        }

        [HttpPost]
        public Task<IActionResult> Create(CreateClubViewModel model) => AsSignedInUser(async userId =>
        {
            model.UserId = userId;
            var result = await _clubAppService.CreateClub(model);
            return CreatedResponse($"/api/clubs/{result.Model?.Id}", result);
        });

        [HttpPut("{id:guid}")]
        public Task<IActionResult> Update(Guid id, ClubDetailViewModel model) => AsSignedInUser(async userId =>
        {
            model.Id = id;
            model.UserId = userId;
            return HttpResponse(await _clubAppService.UpdateClub(model));
        });

        [HttpDelete("{id:guid}")]
        public Task<IActionResult> Delete(Guid id)
            => AsSignedInUser(async userId => HttpResponse(await _clubAppService.DisableClub(id, userId)));

        [HttpPost("{id:guid}/sports")]
        public Task<IActionResult> AddSport(Guid id, ClubSportViewModel model) => AsSignedInUser(async userId =>
        {
            model.ClubId = id;
            model.UserId = userId;
            return CreatedResponse(null, await _clubAppService.AddSportOnClub(model));
        });

        [HttpDelete("{id:guid}/sports/{sportId:guid}")]
        public Task<IActionResult> RemoveSport(Guid id, Guid sportId)
            => AsSignedInUser(async userId => HttpResponse(await _clubAppService.RemoveSportOnClub(id, sportId, userId)));

        /// <summary>Join a club: today the player becomes a member at once; the club's approval (R3) comes in step 5.1.</summary>
        [HttpPost("{id:guid}/membership-requests")]
        public Task<IActionResult> RequestMembership(Guid id, PlayerClubViewModel model) => AsSignedInUser(async userId =>
        {
            model.ClubId = id;
            model.UserId = userId;
            return CreatedResponse($"/api/clubs/{id}/players", await _playerAppService.AddClub(model));
        });

        [HttpDelete("{id:guid}/members/{playerId:guid}")]
        public Task<IActionResult> RemoveMember(Guid id, Guid playerId)
            => AsSignedInUser(async userId => HttpResponse(await _playerAppService.RemoveClub(playerId, id, userId)));
    }
}
