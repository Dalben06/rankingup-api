using RankingUp.Domain.Accounts;
using RankingUp.Domain.Common;

namespace RankingUp.Application.Accounts
{
    /// <summary>
    /// The account rules of ASP.NET Core Identity (tech plan decision 8): password and email validation, password
    /// hashing and sign-in lockout. Implemented in the infrastructure, so the application does not depend on
    /// ASP.NET Core.
    /// </summary>
    /// <remarks>Both methods write through the unit of work: call them inside the use case's transaction.</remarks>
    public interface IAccountIdentity
    {
        /// <summary>Validates the email and password, then writes the user with its password hash.</summary>
        /// <returns>The broken rules; empty when the user was written.</returns>
        Task<IReadOnlyList<Notification>> CreateAsync(User user, string password);

        /// <summary>
        /// Checks the password with lockout on: wrong passwords in a row lock the account for a while, and a locked
        /// account is refused even with the right password.
        /// </summary>
        Task<PasswordCheck> CheckPasswordAsync(string email, string password);
    }

    public enum PasswordCheckStatus
    {
        Succeeded,
        Failed,
        LockedOut,
    }

    /// <param name="Status">Whether the password was right, wrong, or refused because the account is locked.</param>
    /// <param name="User">The signed-in user; set only when <paramref name="Status"/> is <see cref="PasswordCheckStatus.Succeeded"/>.</param>
    public sealed record PasswordCheck(PasswordCheckStatus Status, User? User);
}
