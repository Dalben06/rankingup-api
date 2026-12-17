using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using RankingUp.Application.Accounts;
using RankingUp.Domain.Accounts;
using RankingUp.Domain.Common;

namespace RankingUp.Infrastructure.Identity
{
    /// <summary>
    /// <see cref="IAccountIdentity"/> on ASP.NET Core Identity core: <see cref="UserManager{TUser}"/> creates the user and
    /// <see cref="SignInManager{TUser}.CheckPasswordSignInAsync"/> checks the password with lockout.
    /// </summary>
    public sealed class AccountIdentity : IAccountIdentity
    {
        private readonly UserManager<User> _userManager;
        private readonly SignInManager<User> _signInManager;
        private readonly IdentityOptions _options;

        public AccountIdentity(UserManager<User> userManager, SignInManager<User> signInManager, IOptions<IdentityOptions> options)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _options = options.Value;
        }

        public async Task<IReadOnlyList<Notification>> CreateAsync(User user, string password)
        {
            var result = await _userManager.CreateAsync(user, password);
            return [.. result.Errors.Select(ToNotification).DistinctBy(notification => notification.Code)];
        }

        public async Task<PasswordCheck> CheckPasswordAsync(string email, string password)
        {
            var user = await _userManager.FindByEmailAsync(email);
            if (user is null)
                return new PasswordCheck(PasswordCheckStatus.Failed, null);

            var result = await _signInManager.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true);
            if (result.Succeeded)
                return new PasswordCheck(PasswordCheckStatus.Succeeded, user);

            return new PasswordCheck(result.IsLockedOut ? PasswordCheckStatus.LockedOut : PasswordCheckStatus.Failed, null);
        }

        /// <remarks>The email is also the user name, so a taken or invalid email is reported once for both.</remarks>
        private Notification ToNotification(IdentityError error) => error.Code switch
        {
            nameof(IdentityErrorDescriber.DuplicateEmail) or nameof(IdentityErrorDescriber.DuplicateUserName)
                => new Notification("account.email_already_used", "E-mail já cadastrado!"),
            nameof(IdentityErrorDescriber.InvalidEmail) or nameof(IdentityErrorDescriber.InvalidUserName)
                => new Notification("account.email_invalid", "E-mail inválido!"),
            nameof(IdentityErrorDescriber.PasswordTooShort)
                => new Notification("account.password_too_short",
                    $"A Senha deve ter pelo menos {_options.Password.RequiredLength} caracteres",
                    new Dictionary<string, object> { ["min"] = _options.Password.RequiredLength }),
            _ => new Notification("account.not_created", "Não foi possível criar a conta."),
        };
    }
}
