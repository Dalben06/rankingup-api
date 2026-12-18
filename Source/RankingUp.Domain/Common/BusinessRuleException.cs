namespace RankingUp.Domain.Common
{
    /// <summary>
    /// A business rule refused the request. Its <see cref="Code"/> comes from a context's error catalog and is returned
    /// as a 400 response by the API's exception handler.
    /// </summary>
    public class BusinessRuleException : Exception
    {
        public BusinessRuleException(string code) : base(code)
        {
            Code = code;
        }

        public string Code { get; }
    }
}
