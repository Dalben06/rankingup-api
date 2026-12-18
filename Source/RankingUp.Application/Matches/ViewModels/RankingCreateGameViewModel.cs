using RankingUp.Domain.Matches;
using RankingUp.Application.Common.ViewModels;
using System.ComponentModel.DataAnnotations;

namespace RankingUp.Application.Matches.ViewModels
{
    public class RankingCreateGameViewModel : BaseViewModel
    {
        [Required(ErrorMessage = MatchErrors.TeamOnePointsRequired)]
        public int TeamOneGamePoints { get; set; }
        [Required(ErrorMessage = MatchErrors.TeamTwoPointsRequired)]
        public int TeamTwoGamePoints { get; set; }
        [Required(ErrorMessage = MatchErrors.TeamOneRequired)]
        public Guid TeamOneUUId { get; set; }
        [Required(ErrorMessage = MatchErrors.TeamTwoRequired)]
        public Guid TeamTwoUUId { get; set; }
        [Required(ErrorMessage = MatchErrors.SessionRequired)]
        public Guid TournamentUUId { get; set; }


        public string? TeamOnePlayerName { get; set; }
        public string? TeamTwoPlayerName { get; set; }

    }
}
