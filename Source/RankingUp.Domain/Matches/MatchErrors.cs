namespace RankingUp.Domain.Matches
{
    /// <summary>Error codes of matches (tech plan decision 15; listed in <c>doc/error-codes.md</c>).</summary>
    public static class MatchErrors
    {
        public const string NotFound = "match.not_found";
        public const string SessionNotFound = "match.session_not_found";
        public const string SessionRequired = "match.session_required";
        public const string TeamOneNotFound = "match.team_one_not_found";
        public const string TeamOneRequired = "match.team_one_required";
        public const string TeamTwoNotFound = "match.team_two_not_found";
        public const string TeamTwoRequired = "match.team_two_required";
        public const string SameTeamOnBothSides = "match.same_team_on_both_sides";
        public const string TeamNotInSession = "match.team_not_in_session";
        public const string TeamOnePointsRequired = "match.team_one_points_required";
        public const string TeamTwoPointsRequired = "match.team_two_points_required";
        public const string FinishedRequired = "match.finished_required";
        public const string FinishedWithTiedScore = "match.finished_with_tied_score";
    }
}
