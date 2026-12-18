using RankingUp.Domain.Players;
using RankingUp.Application.Common.ViewModels;
using System.ComponentModel.DataAnnotations;

namespace RankingUp.Application.Players.ViewModels
{
    public class PlayerClubViewModel : BaseViewModel
    {
        [Required(ErrorMessage = PlayerErrors.Required)]
        public Guid PlayerUUId { get; set; }
        [Required(ErrorMessage = PlayerErrors.ClubRequired)]
        public Guid ClubUUId { get; set; }

    }
}
