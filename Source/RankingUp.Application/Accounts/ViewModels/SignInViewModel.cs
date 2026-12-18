using RankingUp.Domain.Accounts;
using System.ComponentModel.DataAnnotations;

namespace RankingUp.Application.Accounts.ViewModels
{
    public class SignInViewModel
    {
        [Required(ErrorMessage = AuthErrors.EmailRequired)]
        public string Email { get; set; } = string.Empty;
        [Required(ErrorMessage = AuthErrors.PasswordRequired)]
        public string Password { get; set; } = string.Empty;
    }
}
