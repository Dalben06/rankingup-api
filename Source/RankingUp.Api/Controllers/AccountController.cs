using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using RankingUp.Api.Errors;
using RankingUp.Application.Accounts.Services;
using RankingUp.Application.Accounts.ViewModels;
using RankingUp.Domain.Accounts;

namespace RankingUp.Api.Controllers
{
    /// <summary>Sign-up, sign-in and the signed-in account (R2, plan step 3.4a).</summary>
    [ApiController]
    public class AccountController : ApiController
    {
        private readonly IAccountAppService _accountAppService;

        public AccountController(IAccountAppService accountAppService)
        {
            _accountAppService = accountAppService;
        }

        /// <summary>Sign up: creates the account and its player profile together.</summary>
        [HttpPost("api/accounts")]
        public async Task<IActionResult> SignUp(SignUpViewModel model)
        {
            return CreatedResponse("/api/me", await _accountAppService.SignUp(model));
        }

        /// <summary>Sign in: returns the JWT, valid 7 days.</summary>
        [HttpPost("api/tokens")]
        public async Task<IActionResult> SignIn(SignInViewModel model)
        {
            return HttpResponse(await _accountAppService.SignIn(model));
        }

        /// <summary>The signed-in account and its single player profile.</summary>
        [Authorize]
        [HttpGet("api/me")]
        public async Task<IActionResult> Me()
        {
            if (!Guid.TryParse(User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var userUUId))
                return Unauthorized(ErrorResponse.Envelope(AuthErrors.SignInRequired));

            return HttpResponse(await _accountAppService.GetAccount(userUUId));
        }
    }
}
