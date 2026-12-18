using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RankingUp.Application.Clubs.Services;
using RankingUp.Application.Sports.Services;

namespace RankingUp.Api.Controllers
{
    /// <summary>Sports: read-only and public (R1).</summary>
    [Route("api/sports")]
    public class SportController : ApiController
    {
        private readonly ISportAppService _sportAppService;
        private readonly IClubAppService _clubAppService;

        public SportController(ISportAppService sportAppService, IClubAppService clubAppService)
        {
            _sportAppService = sportAppService;
            _clubAppService = clubAppService;
        }

        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            return HttpResponse(await _sportAppService.GetAllSports());
        }

        [AllowAnonymous]
        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetById(Guid id)
        {
            return HttpResponse(await _sportAppService.GetSportById(id));
        }

        /// <summary>The clubs that offer the sport.</summary>
        [AllowAnonymous]
        [HttpGet("{id:guid}/clubs")]
        public async Task<IActionResult> GetClubs(Guid id)
        {
            return HttpResponse(await _clubAppService.GetClubsFromSports(id));
        }
    }
}
