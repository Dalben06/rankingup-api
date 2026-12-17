using RankingUp.Application.Players.ViewModels;

namespace RankingUp.Application.Accounts.ViewModels
{
    /// <summary>The signed-in account and its single player profile (R2: one account is one player).</summary>
    public class AccountViewModel
    {
        public Guid UUId { get; set; }
        public string Email { get; set; } = string.Empty;
        public PlayerViewModel Player { get; set; } = new();
    }
}
