using RankingUp.Domain.Sports;
using RankingUp.Application.Common.ViewModels;
using System.ComponentModel.DataAnnotations;

namespace RankingUp.Application.Sports.ViewModels
{
    public class SportViewModel : BaseViewModel
    {
        [Required(ErrorMessage = SportErrors.NameRequired)]
        [StringLength(50, ErrorMessage = SportErrors.NameTooLong)]
        public string Name { get; set; } = string.Empty;
        [Required(ErrorMessage = SportErrors.DescriptionRequired)]
        [StringLength(50, ErrorMessage = SportErrors.DescriptionTooLong)]
        public string Description { get; set; } = string.Empty;
    }
}
