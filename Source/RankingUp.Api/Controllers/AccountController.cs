using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using RankingUp.Api.Setup;
using RankingUp.Application.Accounts.Services;
using RankingUp.Application.Accounts.ViewModels;

namespace RankingUp.Api.Controllers
{
    /// <summary>Sign-up, sign-in and the signed-in account (R2, plan step 3.4a).</summary>
    public class AccountController : ApiController
    {
        private readonly IAccountAppService _accountAppService;

        public AccountController(IAccountAppService accountAppService)
        {
            _accountAppService = accountAppService;
        }

        /// <summary>Sign up: creates the account and its player profile together.</summary>
        [AllowAnonymous]
        [EnableRateLimiting(RateLimitConfig.SignUpPolicy)]
        [HttpPost("api/accounts")]
        [ProducesResponseType(StatusCodes.Status201Created)]
        public async Task<ActionResult<DataResponse<AccountViewModel>>> SignUp(SignUpViewModel model)
        {
            return CreatedResponse("/api/me", await _accountAppService.SignUp(model));
        }

        /// <summary>Sign in: returns the JWT, valid 7 days.</summary>
        [AllowAnonymous]
        [EnableRateLimiting(RateLimitConfig.SignInPolicy)]
        [HttpPost("api/tokens")]
        public async Task<ActionResult<DataResponse<AccessTokenViewModel>>> SignIn(SignInViewModel model)
        {
            return HttpResponse(await _accountAppService.SignIn(model));
        }

        /// <summary>The signed-in account and its single player profile.</summary>
        [HttpGet("api/me")]
        public async Task<ActionResult<DataResponse<AccountViewModel>>> Me()
        {
            if (SignedInUserUUId() is not Guid userUUId)
                return SignInRequired();

            return HttpResponse(await _accountAppService.GetAccount(userUUId));
        }
    }
}
