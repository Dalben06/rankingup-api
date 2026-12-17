using Dapper.Contrib.Extensions;
using RankingUp.Domain.Common;
using RankingUp.Domain.Players;

namespace RankingUp.Domain.Sessions
{
    [Table("TournamentTeams")]
    public sealed class SessionParticipant : AuditEntity
    {
        public SessionParticipant() : base(0)
        {

        }
        public SessionParticipant(RankingSession? tournament, Player? player, bool IsActive, int UserId) : base(UserId)
        {
            SetTournament(tournament);
            SetTeam(player);
            this.IsActive = IsActive;
        }

        public int TournamentId { get; private set; }
        public int TeamId { get; private set; }
        public bool IsActive { get; private set; }

        [Computed]
        public RankingSession? Tournament { get; set; }
        [Computed]
        public Player? Player { get; set; }

        public void ActivePlayer()
        {
            IsActive = true;
        }

        public void InativePlayer(int UserId)
        {
            IsActive = false;
            UpdatePersonId = UserId;
        }

        public override void Disable(long IdUsuario)
        {
            IsDeleted = true;
            DeletePersonId = UpdatePersonId = (int)IdUsuario;
        }

        public void SetTournament(RankingSession? tour)
        {
            if (tour is null)
                this.AddNotification("session.not_found", "Torneio não encontrado!");

            this.Tournament = tour;
            this.TournamentId = tour?.Id ?? 0;
        }

        public void SetTeam(Player? players)
        {
            if (players is null)
                this.AddNotification("player.not_found", "Jogador não encontrado!");

            this.Player = players;
            this.TeamId = players?.Id ?? 0;
        }

        public override void Validate()
        {


        }
    }
}
