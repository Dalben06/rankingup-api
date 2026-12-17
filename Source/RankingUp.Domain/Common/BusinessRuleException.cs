namespace RankingUp.Domain.Common
{
    /// <summary>
    /// A business rule refused the request. Its message is meant for the client and is returned as a
    /// 400 response by the API's exception handler.
    /// </summary>
    public class BusinessRuleException : Exception
    {
        public BusinessRuleException(string message) : base(message)
        {
        }
    }
}
