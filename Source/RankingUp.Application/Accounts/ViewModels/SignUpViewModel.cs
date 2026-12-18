using RankingUp.Domain.Accounts;
using System.ComponentModel.DataAnnotations;

namespace RankingUp.Application.Accounts.ViewModels
{
    /// <remarks>The password rules (at least 8 characters, nothing else) are checked by Identity, not here.</remarks>
    public class SignUpViewModel
    {
        [Required(ErrorMessage = AccountErrors.NameRequired)]
        [StringLength(50, ErrorMessage = AccountErrors.NameTooLong)]
        public string Name { get; set; } = string.Empty;
        [Required(ErrorMessage = AccountErrors.EmailRequired)]
        [StringLength(256, ErrorMessage = AccountErrors.EmailTooLong)]
        public string Email { get; set; } = string.Empty;
        [Required(ErrorMessage = AccountErrors.PasswordRequired)]
        public string Password { get; set; } = string.Empty;
    }
}
