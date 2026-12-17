using Dapper.Contrib.Extensions;
using RankingUp.Domain.Common;

namespace RankingUp.Domain.Sessions
{
    [Table("RankingQueues")]
    public sealed class SessionQueueEntry : AuditEntity
    {
        public int TournamentId { get; private set; }
        public int TeamId { get; private set; }

        public SessionQueueEntry() : base(0)
        {

        }
        public SessionQueueEntry(RankingSession? tournaments, SessionParticipant? team, int UserId) : base(UserId)
        {
            SetTeam(team);
            SetTournament(tournaments);
        }

        [Computed]
        public RankingSession? Tournament { get; set; }
        [Computed]
        public SessionParticipant? Team { get; set; }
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

        public void SetTeam(SessionParticipant? Team)
        {
            if (Team is null)
                this.AddNotification("session.participant_not_found", "Jogador não encontrado!");

            this.Team = Team;
            this.TeamId = Team?.Id ?? 0;
        }

        public override void Validate()
        {


        }

    }
}
