using Microsoft.AspNetCore.Mvc;
using RankingUp.Application.Matches.ViewModels;
using RankingUp.Application.Sessions.Services;

namespace RankingUp.Api.Controllers
{
    /// <summary>A match of a session: its score and whether it is finished. Matches are listed under their session.</summary>
    [Route("api/matches")]
    public class MatchController : ApiController
    {
        private readonly IRankingGameService _rankingGameAppService;

        public MatchController(IRankingGameService rankingGameService)
        {
            _rankingGameAppService = rankingGameService;
        }

        [HttpPut("{id:guid}")]
        public Task<ActionResult<DataResponse<RankingGameDetailViewModel>>> Update(Guid id, RankingGameDetailViewModel model) => AsSignedInUser(async userId =>
        {
            model.Id = id;
            model.UserId = userId;
            return HttpResponse(await _rankingGameAppService.UpdateGame(model));
        });
    }
}
