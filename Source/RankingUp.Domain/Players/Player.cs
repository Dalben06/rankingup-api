using Dapper.Contrib.Extensions;
using RankingUp.Domain.Clubs;
using RankingUp.Domain.Common;
using RankingUp.Domain.Common.Extensions;
using RankingUp.Domain.Sports;

namespace RankingUp.Domain.Players
{
    [Table("Players")]
    public sealed class Player : AuditEntity
    {
        public int UserId { get; private set; }
        public string? Name { get; private set; }
        public string? Description { get; private set; }
        public string? Phone { get; private set; }

        [Computed]
        public ICollection<Club>? Clubs { get; set; }

        [Computed]
        public ICollection<Sport>? Sports { get; set; }


        public Player() : base(0)
        {
        }

        /// <remarks>Name and phone may be null when a player is added quickly to a ranking.</remarks>
        public Player(int userId, string? name, string? description, string? phone) : base(userId)
        {
            UserId = userId;
            Name = name;
            Description = description;
            Phone = phone.OnlyNumbers();

            Validate();
        }

        /// <remarks>Sign-up writes the player before its account exists, then links the two (R2: one account is one player).</remarks>
        public void LinkAccount(int userId)
        {
            UserId = UpdatePersonId = userId;
        }

        public override void Disable(long IdUsuario)
        {
            DeletePersonId = UpdatePersonId = (int)IdUsuario;
            IsDeleted = true;
        }

        public override void Validate() { }
    }
}
