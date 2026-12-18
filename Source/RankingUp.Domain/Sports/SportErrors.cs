namespace RankingUp.Domain.Sports
{
    /// <summary>Error codes of sports (tech plan decision 15; listed in <c>doc/error-codes.md</c>).</summary>
    public static class SportErrors
    {
        public const string NotFound = "sport.not_found";
        public const string NameRequired = "sport.name_required";
        public const string NameTooLong = "sport.name_too_long";
        public const string DescriptionRequired = "sport.description_required";
        public const string DescriptionTooLong = "sport.description_too_long";
    }
}
