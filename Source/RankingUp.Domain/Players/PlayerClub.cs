using Dapper.Contrib.Extensions;
using RankingUp.Domain.Clubs;
using RankingUp.Domain.Common;

namespace RankingUp.Domain.Players
{
    [Table("PlayerClubs")]
    public sealed class PlayerClub : AuditEntity
    {
        public int PlayerId { get; private set; }
        public int ClubId { get; private set; }
        public bool IsActive { get; private set; }

        public PlayerClub() : base(0)
        {

        }
        public PlayerClub(bool IsActive, int UserId, Club club, Player player) : base(UserId)
        {
            this.IsActive = IsActive;
            SetPlayer(player);
            SetClub(club);
            Validate();
        }

        [Computed]
        public Club? Club { get; private set; }

        [Computed]
        public Player? Player { get; private set; }

        private void SetClub(Club Club)
        {
            this.Club = Club;
            this.ClubId = Club.Id;
        }

        private void SetPlayer(Player Player)
        {
            this.Player = Player;
            this.PlayerId = Player.Id;
        }


        public override void Disable(long IdUsuario)
        {
            DeletePersonId = UpdatePersonId = (int)IdUsuario;
            IsDeleted = true;
            IsActive = false;
        }

        public override void Validate() { }

    }
}
