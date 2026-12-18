namespace RankingUp.Domain.Sessions
{
    /// <summary>Error codes of ranking sessions (tech plan decision 15; listed in <c>doc/error-codes.md</c>).</summary>
    public static class SessionErrors
    {
        public const string NotFound = "session.not_found";
        public const string Required = "session.required";
        public const string AlreadyFinished = "session.already_finished";
        public const string Inactive = "session.inactive";
        public const string MatchesInProgress = "session.matches_in_progress";
        public const string ClubMembersOnly = "session.club_members_only";
        public const string PlayerAlreadyJoined = "session.player_already_joined";
        public const string PlayerRequired = "session.player_required";
        public const string ParticipantNotFound = "session.participant_not_found";
        public const string PlayerInMatchInProgress = "session.player_in_match_in_progress";
        public const string NotEnoughPlayersInQueue = "session.not_enough_players_in_queue";
        public const string NotEnoughDistinctPlayersInQueue = "session.not_enough_distinct_players_in_queue";
        public const string SimultaneousMatchesLimitReached = "session.simultaneous_matches_limit_reached";
        public const string NameRequired = "session.name_required";
        public const string NameTooLong = "session.name_too_long";
        public const string DescriptionRequired = "session.description_required";
        public const string DescriptionTooLong = "session.description_too_long";
        public const string SameInformationClubRequired = "session.same_information_club_required";
        public const string EmailTooLong = "session.email_too_long";
        public const string EventDateRequired = "session.event_date_required";
        public const string EventHourStartRequired = "session.event_hour_start_required";
        public const string EventHourEndRequired = "session.event_hour_end_required";
        public const string ClubRequired = "session.club_required";
        public const string OnlyClubMembersRequired = "session.only_club_members_required";
        public const string PriceRequired = "session.price_required";
        public const string MemberPriceRequired = "session.member_price_required";
        public const string MatchSameTimeRequired = "session.match_same_time_required";
        public const string AddressInvalid = "session.address_invalid";
        public const string AddressNumberInvalid = "session.address_number_invalid";
        public const string StateInvalid = "session.state_invalid";
        public const string CountryInvalid = "session.country_invalid";
        public const string PhoneInvalid = "session.phone_invalid";
        public const string PostalCodeInvalid = "session.postal_code_invalid";
    }
}
