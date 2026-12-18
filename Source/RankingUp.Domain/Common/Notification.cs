namespace RankingUp.Domain.Common
{
    /// <summary>
    /// A rule the request broke: a stable code in the <c>context.rule_in_snake_case</c> format from a context's error
    /// catalog (tech plan decision 15) with its variable values in <see cref="Args"/>. The API sends only these; the apps
    /// translate the code (R2).
    /// </summary>
    public sealed record Notification(string Code, IReadOnlyDictionary<string, object> Args)
    {
        public Notification(string code) : this(code, new Dictionary<string, object>())
        {
        }
    }
}
