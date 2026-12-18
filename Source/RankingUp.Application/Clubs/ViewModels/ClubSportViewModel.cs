using RankingUp.Domain.Clubs;
using RankingUp.Application.Common.ViewModels;
using System.ComponentModel.DataAnnotations;

namespace RankingUp.Application.Clubs.ViewModels
{
    public class ClubSportViewModel : BaseViewModel
    {
        [Required(ErrorMessage = ClubErrors.SportRequired)]
        public Guid SportId { get; set; }
        [Required(ErrorMessage = ClubErrors.Required)]
        public Guid ClubId { get; set; }

    }
}
