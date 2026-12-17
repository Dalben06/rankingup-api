using RankingUp.Domain.Sessions;
using RankingUp.Domain.Players;

namespace RankingUp.Infrastructure.Persistence.Sessions
{
    public sealed class SessionParticipantRepository : ISessionParticipantRepository
    {

        private readonly IBaseRepository _baseRepository;

        public SessionParticipantRepository(IBaseRepository baseRepository)
        {
            _baseRepository = baseRepository;
        }

        // Todo verificar quando tiver o Times
        private string GetDefaultSql()
        {
            return @"
             SELECT TournamentTeams.*, Tournaments.*,Players.*
             FROM TournamentTeams

             INNER JOIN Tournaments
             ON Tournaments.Id = TournamentTeams.TournamentId

             INNER JOIN Players
             ON Players.Id = TournamentTeams.TeamId

             WHERE 1 = 1
             AND TournamentTeams.IsDeleted = FALSE
             AND Tournaments.IsDeleted = FALSE 
             AND Players.IsDeleted = FALSE 
             AND TournamentTeams.IsActive = TRUE
             ";
        }

        public Task<IEnumerable<SessionParticipant>> GetAllByTournament(Guid Id)
            => _baseRepository.GetAsync<SessionParticipant, RankingSession, Player>(GetDefaultSql() + " AND Tournaments.UUId = @Id", SQLMapPlayer(), new { Id });
        public Task<SessionParticipant?> GetById(Guid Id) => _baseRepository.GetByIdAsync<SessionParticipant, RankingSession, Player>(GetDefaultSql(), Id, SQLMapPlayer());
        public Task<SessionParticipant?> GetById(int Id) => _baseRepository.GetByIdAsync<SessionParticipant, RankingSession, Player>(GetDefaultSql(), Id, SQLMapPlayer());
        public Task<SessionParticipant> InsertAsync(SessionParticipant entity) => _baseRepository.InsertAsync<SessionParticipant>(entity);
        public Task<bool> UpdateAsync(SessionParticipant entity) => _baseRepository.UpdateAsync<SessionParticipant>(entity);
        public Task<bool> DeleteAsync(SessionParticipant entity) => _baseRepository.DeleteAsync<SessionParticipant>(entity);

        private Func<SessionParticipant, RankingSession, Player, SessionParticipant> SQLMapPlayer()
        {
            var dic = new Dictionary<long, SessionParticipant>();
            return (team, Tour, player) =>
            {
                if (dic.TryGetValue(team.Id, out var existingTeam))
                {
                    team = existingTeam;
                }
                else
                {
                    team.SetTournament(Tour);
                    team.SetTeam(player);
                    dic.Add(team.Id, team);
                }

                return team;
            };

        }


    }
}
