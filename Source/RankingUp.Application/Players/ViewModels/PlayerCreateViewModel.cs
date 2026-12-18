using RankingUp.Domain.Players;
using RankingUp.Application.Common.ViewModels;
using System.ComponentModel.DataAnnotations;

namespace RankingUp.Application.Players.ViewModels
{
    public class PlayerCreateViewModel : BaseViewModel
    {
        [Required(ErrorMessage = PlayerErrors.NameRequired)]
        [StringLength(50, ErrorMessage = PlayerErrors.NameTooLong)]
        public string Name { get; set; } = string.Empty;
        [StringLength(100, ErrorMessage = PlayerErrors.DescriptionTooLong)]
        public string? Description { get; set; }
        [Required(ErrorMessage = PlayerErrors.PhoneRequired)]
        [StringLength(20, ErrorMessage = PlayerErrors.PhoneTooLong)]
        public string Phone { get; set; } = string.Empty;

        public Guid ClubUUId { get; set; }
        public Guid SportUUId { get; set; }
    }
}
