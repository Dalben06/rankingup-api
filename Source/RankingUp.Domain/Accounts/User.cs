using Dapper.Contrib.Extensions;
using RankingUp.Domain.Common;

namespace RankingUp.Domain.Accounts
{
    /// <summary>
    /// An account: what a person signs in with (R2, tech plan decision 8). One account is one player, so every user
    /// points to exactly one <see cref="PlayerId"/>.
    /// </summary>
    /// <remarks>
    /// The password, email normalization, security stamp and lockout fields are owned by ASP.NET Core Identity, which
    /// reads and writes them through the user store; the email is also Identity's user name.
    /// </remarks>
    [Table("Users")]
    public sealed class User : AuditEntity
    {
        public int PlayerId { get; private set; }
        public string Email { get; set; } = string.Empty;
        public string NormalizedEmail { get; set; } = string.Empty;
        public string? PasswordHash { get; set; }
        public string? SecurityStamp { get; set; }
        public bool LockoutEnabled { get; set; }
        public DateTimeOffset? LockoutEnd { get; set; }
        public int AccessFailedCount { get; set; }

        public User() : base(0)
        {
        }

        /// <remarks>Created by the person signing up, before anyone is signed in: the audit columns hold 0.</remarks>
        public User(string email, int playerId) : base(0)
        {
            Email = email;
            PlayerId = playerId;
            LockoutEnabled = true;
        }

        public override void Disable(long IdUsuario)
        {
            DeletePersonId = UpdatePersonId = (int)IdUsuario;
            IsDeleted = true;
        }

        public override void Validate() { }
    }
}
