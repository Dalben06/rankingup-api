using RankingUp.Application.Accounts.ViewModels;
using RankingUp.Application.Players.Mappings;
using RankingUp.Domain.Accounts;
using RankingUp.Domain.Players;

namespace RankingUp.Application.Accounts.Mappings
{
    /// <summary>Maps accounts and access tokens to their view models (tech plan decision 6).</summary>
    public static class AccountMappings
    {
        public static AccountViewModel ToViewModel(this User user, Player player) => new()
        {
            UUId = user.UUId,
            Email = user.Email,
            Player = player.ToViewModel(),
        };

        public static AccessTokenViewModel ToViewModel(this AccessToken token) => new()
        {
            AccessToken = token.Token,
            ExpiresAt = token.ExpiresAt,
        };
    }
}
