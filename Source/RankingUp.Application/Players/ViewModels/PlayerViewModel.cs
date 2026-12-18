using RankingUp.Domain.Players;
using RankingUp.Application.Clubs.ViewModels;
using RankingUp.Application.Common.ViewModels;
using RankingUp.Application.Sports.ViewModels;
using System.ComponentModel.DataAnnotations;

namespace RankingUp.Application.Players.ViewModels
{
    public class PlayerViewModel : BaseViewModel
    {
        [Required(ErrorMessage = PlayerErrors.NameRequired)]
        [StringLength(50, ErrorMessage = PlayerErrors.NameTooLong)]
        public string? Name { get; set; }
        [Required(ErrorMessage = PlayerErrors.DescriptionRequired)]
        [StringLength(100, ErrorMessage = PlayerErrors.DescriptionTooLong)]
        public string? Description { get; set; }
        [Required(ErrorMessage = PlayerErrors.PhoneRequired)]
        [StringLength(20, ErrorMessage = PlayerErrors.PhoneTooLong)]
        public string? Phone { get; set; }
        public IEnumerable<ClubViewModel>? Clubs { get; set; }
        public IEnumerable<SportViewModel>? Sports { get; set; }

    }
}
