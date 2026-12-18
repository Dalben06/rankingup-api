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

        /// <remarks>
        /// Name and phone may be null when a player is added quickly to a ranking. <paramref name="personId"/> is who
        /// creates the player (the audit columns); the player has no account until <see cref="LinkAccount"/>.
        /// </remarks>
        public Player(int personId, string? name, string? description, string? phone) : base(personId)
        {
            Name = name;
            Description = description;
            Phone = phone.OnlyNumbers();

            Validate();
        }

        /// <remarks>The link to the player's account is kept: whoever edits the profile does not become its owner.</remarks>
        public void Update(string? name, string? description, string? phone, int personId)
        {
            Name = name;
            Description = description;
            Phone = phone.OnlyNumbers();
            UpdatePersonId = personId;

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
