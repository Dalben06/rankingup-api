using RankingUp.Application.Common.ViewModels;
using System.ComponentModel.DataAnnotations;

namespace RankingUp.Application.Sports.ViewModels
{
    public class SportViewModel : BaseViewModel
    {
        [Required(ErrorMessage = "O Nome do Esporte é obrigatório")]
        [StringLength(50, ErrorMessage = "O Nome do Esporte pode ter no maxino {1} caracteres")]
        public string Name { get; set; } = string.Empty;
        [Required(ErrorMessage = "O Descrição do Esporte é obrigatório")]
        [StringLength(50, ErrorMessage = "O Descrição do Esporte pode ter no maximo {1} caracteres")]
        public string Description { get; set; } = string.Empty;
    }
}
