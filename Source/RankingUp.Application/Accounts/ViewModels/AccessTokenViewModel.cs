namespace RankingUp.Application.Accounts.ViewModels
{
    /// <summary>The JWT to send as <c>Authorization: Bearer {AccessToken}</c>, and when it expires.</summary>
    public class AccessTokenViewModel
    {
        public string AccessToken { get; set; } = string.Empty;
        public string TokenType { get; set; } = "Bearer";
        public DateTimeOffset ExpiresAt { get; set; }
    }
}
