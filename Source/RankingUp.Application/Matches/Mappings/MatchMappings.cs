using RankingUp.Application.Matches.ViewModels;
using RankingUp.Domain.Matches;

namespace RankingUp.Application.Matches.Mappings
{
    /// <summary>Maps matches to their view model (tech plan decision 6).</summary>
    public static class MatchMappings
    {
        /// <remarks>Winner and loser names stay null until the match is finished.</remarks>
        public static RankingGameDetailViewModel ToViewModel(this Match match) => new()
        {
            UUId = match.UUId,
            TeamOneGamePoints = match.TeamOneGamePoints,
            TeamTwoGamePoints = match.TeamTwoGamePoints,
            IsFinished = match.IsFinished,
            TeamOnePlayerName = match.TeamOne?.Player?.Name,
            TeamTwoPlayerName = match.TeamTwo?.Player?.Name,
            TournamentName = match.Tournament?.Name,
            TournamentDescription = match.Tournament?.Description,
            WinnerPlayerName = match.Winner?.Player?.Name,
            LoserPlayerName = match.Loser?.Player?.Name,
            CreateDate = match.CreateDate,
            UpdateDate = match.UpdateDate,
        };

        public static IEnumerable<RankingGameDetailViewModel> ToViewModels(this IEnumerable<Match> matches)
            => matches.Select(ToViewModel).ToList();
    }
}
