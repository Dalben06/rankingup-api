using RankingUp.Domain.Sessions;
using RankingUp.Application.Common.ViewModels;
using System.ComponentModel.DataAnnotations;

namespace RankingUp.Application.Sessions.ViewModels
{
    public class RankingPlayerViewModel : BaseViewModel
    {
        [Required(ErrorMessage = SessionErrors.PlayerRequired)]
        public Guid PlayerUUId { get; set; }
        [Required(ErrorMessage = SessionErrors.Required)]
        public Guid TournamentUUId { get; set; }

        public string? PlayerName { get; set; }
        public bool IsActive { get; set; }
    }
}
