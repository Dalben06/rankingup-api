namespace RankingUp.Domain.Common
{
    /// <summary>
    /// A rule the request broke: a stable code in the <c>context.rule_in_snake_case</c> format (tech plan decision 15)
    /// with its variable values in <see cref="Args"/>.
    /// </summary>
    /// <remarks>
    /// The code stays internal until plan step 3.4b: the API still sends <see cref="Message"/>, the legacy Portuguese
    /// text, so the contract does not change.
    /// </remarks>
    public sealed record Notification(string Code, string Message, IReadOnlyDictionary<string, object> Args)
    {
        public Notification(string code, string message) : this(code, message, new Dictionary<string, object>())
        {
        }
    }
}
