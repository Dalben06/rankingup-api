using Dapper.Contrib.Extensions;
using RankingUp.Domain.Common;
using RankingUp.Domain.Sports;

namespace RankingUp.Domain.Players
{
    [Table("PlayerSports")]
    public sealed class PlayerSport : AuditEntity
    {
        public int PlayerId { get; private set; }
        public int SportId { get; private set; }
        public bool IsActive { get; private set; }

        public PlayerSport() : base(0)
        {

        }
        public PlayerSport(bool IsActive, int UserId, Sport sport, Player player) : base(UserId)
        {
            this.IsActive = IsActive;
            SetPlayer(player);
            SetSport(sport);
            Validate();
        }

        [Computed]
        public Sport? Sport { get; private set; }

        [Computed]
        public Player? Player { get; private set; }

        private void SetSport(Sport Sport)
        {
            this.Sport = Sport;
            this.SportId = Sport.Id;
        }

        private void SetPlayer(Player Player)
        {
            this.Player = Player;
            this.PlayerId = Player.Id;
        }

        public override void Disable(long IdUsuario)
        {
            IsDeleted = true;
            DeletePersonId = UpdatePersonId = (int)IdUsuario;
            IsActive = false;
        }

        public override void Validate() { }
    }
}
