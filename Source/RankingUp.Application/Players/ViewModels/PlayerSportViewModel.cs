using RankingUp.Domain.Players;
using RankingUp.Application.Common.ViewModels;
using System.ComponentModel.DataAnnotations;

namespace RankingUp.Application.Players.ViewModels
{
    public class PlayerSportViewModel : BaseViewModel
    {
        [Required(ErrorMessage = PlayerErrors.Required)]
        public Guid PlayerUUId { get; set; }
        [Required(ErrorMessage = PlayerErrors.SportRequired)]
        public Guid SportUUId { get; set; }

    }
}
