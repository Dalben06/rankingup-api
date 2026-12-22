using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RankingUp.Application.Players.Services;
using RankingUp.Application.Players.ViewModels;

namespace RankingUp.Api.Controllers
{
    /// <summary>Players and the sports they play. Reads are public; every write needs sign-in.</summary>
    [Route("api/players")]
    public class PlayerController : ApiController
    {
        private readonly IPlayerAppService _playerAppService;

        public PlayerController(IPlayerAppService playerAppService)
        {
            _playerAppService = playerAppService;
        }

        [AllowAnonymous]
        [HttpGet]
        public async Task<ActionResult<ListResponse<PlayerViewModel>>> GetAll()
        {
            return HttpResponse(await _playerAppService.GetPlayers());
        }

        [AllowAnonymous]
        [HttpGet("{id:guid}")]
        public async Task<ActionResult<DataResponse<PlayerViewModel>>> GetById(Guid id)
        {
            return HttpResponse(await _playerAppService.GetPlayer(id));
        }

        [HttpPost]
        [ProducesResponseType(StatusCodes.Status201Created)]
        public Task<ActionResult<DataResponse<PlayerViewModel>>> Create(PlayerCreateViewModel model) => AsSignedInUser(async userId =>
        {
            model.UserId = userId;
            var result = await _playerAppService.CreatePlayer(model);
            return CreatedResponse($"/api/players/{result.Model?.Id}", result);
        });

        [HttpPut("{id:guid}")]
        public Task<ActionResult<DataResponse<PlayerViewModel>>> Update(Guid id, PlayerViewModel model) => AsSignedInUser(async userId =>
        {
            model.Id = id;
            model.UserId = userId;
            return HttpResponse(await _playerAppService.UpdatePlayer(model));
        });

        [HttpPost("{id:guid}/sports")]
        [ProducesResponseType(StatusCodes.Status201Created)]
        public Task<ActionResult<DataResponse<PlayerSportViewModel>>> AddSport(Guid id, PlayerSportViewModel model) => AsSignedInUser(async userId =>
        {
            model.PlayerId = id;
            model.UserId = userId;
            return CreatedResponse(null, await _playerAppService.AddSport(model));
        });

        [HttpDelete("{id:guid}/sports/{sportId:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public Task<IActionResult> RemoveSport(Guid id, Guid sportId)
            => AsSignedInUser(async userId => HttpResponse(await _playerAppService.RemoveSport(id, sportId, userId)));
    }
}
