using RankingUp.Application.Common.ViewModels;
using System.ComponentModel.DataAnnotations;

namespace RankingUp.Application.Clubs.ViewModels
{
    public class ClubSportViewModel : BaseViewModel
    {
        [Required(ErrorMessage = "O Esporte é obrigatório")]
        public Guid SportUUId { get; set; }
        [Required(ErrorMessage = "O Clube é obrigatório")]
        public Guid ClubUUId { get; set; }

    }
}
