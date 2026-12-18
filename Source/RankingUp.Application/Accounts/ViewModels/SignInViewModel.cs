using System.ComponentModel.DataAnnotations;

namespace RankingUp.Application.Accounts.ViewModels
{
    public class SignInViewModel
    {
        [Required(ErrorMessage = "O E-mail é obrigatório")]
        public string Email { get; set; } = string.Empty;
        [Required(ErrorMessage = "A Senha é obrigatória")]
        public string Password { get; set; } = string.Empty;
    }
}
