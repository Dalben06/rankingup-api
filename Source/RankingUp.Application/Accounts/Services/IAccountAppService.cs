using RankingUp.Application.Accounts.ViewModels;
using RankingUp.Application.Common.Responses;

namespace RankingUp.Application.Accounts.Services
{
    public interface IAccountAppService
    {
        /// <summary>Creates the account and its player profile together (R2).</summary>
        Task<RequestResponse<AccountViewModel>> SignUp(SignUpViewModel model);

        /// <summary>Checks the email and password, with lockout, and issues the access token.</summary>
        Task<RequestResponse<AccessTokenViewModel>> SignIn(SignInViewModel model);

        /// <summary>The account with the given <c>UUId</c> and its player profile; no data when it does not exist.</summary>
        Task<RequestResponse<AccountViewModel>> GetAccount(Guid userUUId);

        /// <summary>The internal id of the account with the given <c>UUId</c>, for the audit columns; null when it does not exist.</summary>
        Task<int?> FindUserId(Guid userUUId);
    }
}
