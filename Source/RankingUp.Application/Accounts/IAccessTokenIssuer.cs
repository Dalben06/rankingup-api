using RankingUp.Domain.Accounts;

namespace RankingUp.Application.Accounts
{
    /// <summary>Issues the access token a signed-in user sends with every request (tech plan decision 8).</summary>
    public interface IAccessTokenIssuer
    {
        AccessToken Issue(User user);
    }

    public sealed record AccessToken(string Token, DateTimeOffset ExpiresAt);
}
