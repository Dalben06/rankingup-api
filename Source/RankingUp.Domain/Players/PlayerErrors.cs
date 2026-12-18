namespace RankingUp.Domain.Players
{
    /// <summary>Error codes of players (tech plan decision 15; listed in <c>doc/error-codes.md</c>).</summary>
    public static class PlayerErrors
    {
        public const string NotFound = "player.not_found";
        public const string Required = "player.required";
        public const string SportAlreadyAdded = "player.sport_already_added";
        public const string SportNotAdded = "player.sport_not_added";
        public const string SportRequired = "player.sport_required";
        public const string ClubAlreadyJoined = "player.club_already_joined";
        public const string ClubNotJoined = "player.club_not_joined";
        public const string ClubRequired = "player.club_required";
        public const string NameRequired = "player.name_required";
        public const string NameTooLong = "player.name_too_long";
        public const string DescriptionRequired = "player.description_required";
        public const string DescriptionTooLong = "player.description_too_long";
        public const string PhoneRequired = "player.phone_required";
        public const string PhoneTooLong = "player.phone_too_long";
    }
}
