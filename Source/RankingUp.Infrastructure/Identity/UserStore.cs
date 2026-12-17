using Microsoft.AspNetCore.Identity;
using RankingUp.Domain.Accounts;

namespace RankingUp.Infrastructure.Identity
{
    /// <summary>
    /// The Dapper store behind ASP.NET Core Identity core (tech plan decision 8, approved change 2): Identity's
    /// <see cref="UserManager{TUser}"/> and <see cref="SignInManager{TUser}"/> read and write <see cref="User"/> through it,
    /// on the request's unit of work.
    /// </summary>
    /// <remarks>
    /// The email is also the user name, so both names map to the same columns. Email confirmation is not built yet:
    /// no email counts as confirmed.
    /// </remarks>
    public sealed class UserStore : IUserPasswordStore<User>, IUserEmailStore<User>, IUserLockoutStore<User>,
        IUserSecurityStampStore<User>
    {
        private readonly IUserRepository _userRepository;

        public UserStore(IUserRepository userRepository)
        {
            _userRepository = userRepository;
        }

        public Task<string> GetUserIdAsync(User user, CancellationToken cancellationToken)
            => Task.FromResult(user.UUId.ToString());

        public Task<string?> GetUserNameAsync(User user, CancellationToken cancellationToken)
            => Task.FromResult<string?>(user.Email);

        public Task SetUserNameAsync(User user, string? userName, CancellationToken cancellationToken)
        {
            user.Email = userName ?? string.Empty;
            return Task.CompletedTask;
        }

        public Task<string?> GetNormalizedUserNameAsync(User user, CancellationToken cancellationToken)
            => Task.FromResult<string?>(user.NormalizedEmail);

        public Task SetNormalizedUserNameAsync(User user, string? normalizedName, CancellationToken cancellationToken)
        {
            user.NormalizedEmail = normalizedName ?? string.Empty;
            return Task.CompletedTask;
        }

        public async Task<IdentityResult> CreateAsync(User user, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await _userRepository.InsertAsync(user);
            return IdentityResult.Success;
        }

        public async Task<IdentityResult> UpdateAsync(User user, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await _userRepository.UpdateAsync(user);
            return IdentityResult.Success;
        }

        /// <remarks>Soft delete, as every other entity; the person deleting is the user itself.</remarks>
        public async Task<IdentityResult> DeleteAsync(User user, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            user.Disable(user.Id);
            await _userRepository.DeleteAsync(user);
            return IdentityResult.Success;
        }

        public Task<User?> FindByIdAsync(string userId, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Guid.TryParse(userId, out var uuid) ? _userRepository.GetById(uuid) : Task.FromResult<User?>(null);
        }

        public Task<User?> FindByNameAsync(string normalizedUserName, CancellationToken cancellationToken)
            => FindByEmailAsync(normalizedUserName, cancellationToken);

        public Task<User?> FindByEmailAsync(string normalizedEmail, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return _userRepository.GetByNormalizedEmail(normalizedEmail);
        }

        public Task SetEmailAsync(User user, string? email, CancellationToken cancellationToken)
            => SetUserNameAsync(user, email, cancellationToken);

        public Task<string?> GetEmailAsync(User user, CancellationToken cancellationToken)
            => GetUserNameAsync(user, cancellationToken);

        public Task<bool> GetEmailConfirmedAsync(User user, CancellationToken cancellationToken)
            => Task.FromResult(false);

        public Task SetEmailConfirmedAsync(User user, bool confirmed, CancellationToken cancellationToken)
        {
            if (confirmed)
                throw new NotSupportedException("Email confirmation is not built yet.");
            return Task.CompletedTask;
        }

        public Task<string?> GetNormalizedEmailAsync(User user, CancellationToken cancellationToken)
            => GetNormalizedUserNameAsync(user, cancellationToken);

        public Task SetNormalizedEmailAsync(User user, string? normalizedEmail, CancellationToken cancellationToken)
            => SetNormalizedUserNameAsync(user, normalizedEmail, cancellationToken);

        public Task SetPasswordHashAsync(User user, string? passwordHash, CancellationToken cancellationToken)
        {
            user.PasswordHash = passwordHash;
            return Task.CompletedTask;
        }

        public Task<string?> GetPasswordHashAsync(User user, CancellationToken cancellationToken)
            => Task.FromResult(user.PasswordHash);

        public Task<bool> HasPasswordAsync(User user, CancellationToken cancellationToken)
            => Task.FromResult(user.PasswordHash is not null);

        public Task<DateTimeOffset?> GetLockoutEndDateAsync(User user, CancellationToken cancellationToken)
            => Task.FromResult(user.LockoutEnd);

        public Task SetLockoutEndDateAsync(User user, DateTimeOffset? lockoutEnd, CancellationToken cancellationToken)
        {
            user.LockoutEnd = lockoutEnd;
            return Task.CompletedTask;
        }

        public Task<int> IncrementAccessFailedCountAsync(User user, CancellationToken cancellationToken)
        {
            user.AccessFailedCount++;
            return Task.FromResult(user.AccessFailedCount);
        }

        public Task ResetAccessFailedCountAsync(User user, CancellationToken cancellationToken)
        {
            user.AccessFailedCount = 0;
            return Task.CompletedTask;
        }

        public Task<int> GetAccessFailedCountAsync(User user, CancellationToken cancellationToken)
            => Task.FromResult(user.AccessFailedCount);

        public Task<bool> GetLockoutEnabledAsync(User user, CancellationToken cancellationToken)
            => Task.FromResult(user.LockoutEnabled);

        public Task SetLockoutEnabledAsync(User user, bool enabled, CancellationToken cancellationToken)
        {
            user.LockoutEnabled = enabled;
            return Task.CompletedTask;
        }

        public Task SetSecurityStampAsync(User user, string stamp, CancellationToken cancellationToken)
        {
            user.SecurityStamp = stamp;
            return Task.CompletedTask;
        }

        public Task<string?> GetSecurityStampAsync(User user, CancellationToken cancellationToken)
            => Task.FromResult(user.SecurityStamp);

        public void Dispose()
        {
        }
    }
}
