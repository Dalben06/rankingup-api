using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using RankingUp.Api.Errors;
using RankingUp.Application.Accounts.Services;
using RankingUp.Application.Common.Responses;
using RankingUp.Domain.Accounts;

namespace RankingUp.Api.Controllers
{
    /// <summary>
    /// Base of every controller (plan step 3.4c): every action requires a signed-in user unless it is marked
    /// <see cref="AllowAnonymousAttribute"/>, which only public reads, sign-up and sign-in are.
    /// </summary>
    [ApiController]
    [Authorize]
    [Produces("application/json")]
    public abstract class ApiController : ControllerBase
    {
        protected ActionResult<DataResponse<T>> HttpResponse<T>(RequestResponse<T> result) where T : class
        {
            if (result.Notifications.HasNotifications)
                return BadRequest(ErrorResponse.Envelope(result.Notifications.Notifications));

            return Ok(new DataResponse<T> { Data = result.Model });
        }

        protected ActionResult<ListResponse<T>> HttpResponse<T>(RequestResponse<IEnumerable<T>> result) where T : class
        {
            if (result.Notifications.HasNotifications)
                return BadRequest(ErrorResponse.Envelope(result.Notifications.Notifications));

            return Ok(new ListResponse<T> { Data = result.Model ?? [] });
        }

        /// <summary>201 with the created resource (at <paramref name="location"/>, when it can be read), or 400 with the errors.</summary>
        protected ActionResult<DataResponse<T>> CreatedResponse<T>(string? location, RequestResponse<T> result) where T : class
        {
            if (result.Notifications.HasNotifications)
                return HttpResponse(result);

            return Created(location, new DataResponse<T> { Data = result.Model });
        }

        protected IActionResult HttpResponse(NoContentResponse model)
        {
            if (model.Notifications.HasNotifications)
                return BadRequest(ErrorResponse.Envelope(model.Notifications.Notifications));

            return NoContent();
        }

        /// <summary>The <c>UUId</c> of the signed-in account: the token's subject.</summary>
        protected Guid? SignedInUserUUId()
            => Guid.TryParse(User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var userUUId) ? userUUId : null;

        /// <summary>
        /// Runs <paramref name="action"/> with the internal id of the signed-in account, taken from the token and never
        /// from the body; a token whose account no longer exists gets 401 <see cref="AuthErrors.SignInRequired"/>.
        /// </summary>
        protected async Task<IActionResult> AsSignedInUser(Func<int, Task<IActionResult>> action)
            => await SignedInUserId() is int userId ? await action(userId) : SignInRequired();

        /// <inheritdoc cref="AsSignedInUser(Func{int, Task{IActionResult}})"/>
        protected async Task<ActionResult<T>> AsSignedInUser<T>(Func<int, Task<ActionResult<T>>> action)
            => await SignedInUserId() is int userId ? await action(userId) : SignInRequired();

        protected UnauthorizedObjectResult SignInRequired()
            => Unauthorized(ErrorResponse.Envelope(AuthErrors.SignInRequired));

        private async Task<int?> SignedInUserId()
        {
            if (SignedInUserUUId() is not Guid userUUId)
                return null;

            return await HttpContext.RequestServices.GetRequiredService<IAccountAppService>().FindUserId(userUUId);
        }
    }
}
