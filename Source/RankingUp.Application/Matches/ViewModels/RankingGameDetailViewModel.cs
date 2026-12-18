using RankingUp.Domain.Matches;
using RankingUp.Application.Common.ViewModels;
using System.ComponentModel.DataAnnotations;

namespace RankingUp.Application.Matches.ViewModels
{
    public class RankingGameDetailViewModel : BaseViewModel
    {
        [Required(ErrorMessage = MatchErrors.TeamOnePointsRequired)]
        public int TeamOneGamePoints { get; set; }
        [Required(ErrorMessage = MatchErrors.TeamTwoPointsRequired)]
        public int TeamTwoGamePoints { get; set; }
        [Required(ErrorMessage = MatchErrors.FinishedRequired)]
        public bool IsFinished { get; set; }



        public string? TeamOnePlayerName { get; set; }
        public string? TeamTwoPlayerName { get; set; }
        public string? TournamentName { get; set; }
        public string? TournamentDescription { get; set; }

        public string? WinnerPlayerName { get; set; }
        public string? LoserPlayerName { get; set; }

        // TODO retornar a lista de Matches q tiveram

        public string TitleGame => $"{TeamOnePlayerName} vs {TeamTwoPlayerName}";
        public string TitleGamePoints => $"{TeamOneGamePoints} - {TeamTwoGamePoints}";

        public DateTimeOffset CreateDate { get; set; }
        public DateTimeOffset UpdateDate { get; set; }

    }
}
