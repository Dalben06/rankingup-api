using System.ComponentModel.DataAnnotations;

namespace RankingUp.Application.Accounts.ViewModels
{
    /// <remarks>The password rules (at least 8 characters, nothing else) are checked by Identity, not here.</remarks>
    public class SignUpViewModel
    {
        [Required(ErrorMessage = "O Nome do Jogador é obrigatório")]
        [StringLength(50, ErrorMessage = "O Nome do Jogador pode ter no máximo {1} caracteres")]
        public string Name { get; set; } = string.Empty;
        [Required(ErrorMessage = "O E-mail é obrigatório")]
        [StringLength(256, ErrorMessage = "O E-mail pode ter no máximo {1} caracteres")]
        public string Email { get; set; } = string.Empty;
        [Required(ErrorMessage = "A Senha é obrigatória")]
        public string Password { get; set; } = string.Empty;
    }
}
