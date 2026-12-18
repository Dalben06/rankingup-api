namespace RankingUp.Api.Errors
{
    /// <summary>Error codes of a request the API could not read (tech plan decision 15; listed in <c>doc/error-codes.md</c>).</summary>
    public static class RequestErrors
    {
        /// <summary>A field or the body could not be read (wrong type, malformed JSON); <c>args.field</c> names it.</summary>
        public const string FieldInvalid = "request.field_invalid";
    }
}
