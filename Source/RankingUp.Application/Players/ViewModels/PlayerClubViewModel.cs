using RankingUp.Application.Common.ViewModels;
using System.ComponentModel.DataAnnotations;

namespace RankingUp.Application.Players.ViewModels
{
    public class PlayerClubViewModel : BaseViewModel
    {
        [Required(ErrorMessage = "O Jogador é obrigatório")]
        public Guid PlayerUUId { get; set; }
        [Required(ErrorMessage = "O Clube é obrigatório")]
        public Guid ClubUUId { get; set; }

    }
}
