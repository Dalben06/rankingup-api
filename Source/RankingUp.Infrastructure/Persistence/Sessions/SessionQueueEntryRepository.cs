using RankingUp.Domain.Sessions;
using RankingUp.Domain.Players;

namespace RankingUp.Infrastructure.Persistence.Sessions
{
    public sealed class SessionQueueEntryRepository : ISessionQueueEntryRepository
    {
        private readonly IBaseRepository _baseRepository;

        public SessionQueueEntryRepository(IBaseRepository baseRepository)
        {
            _baseRepository = baseRepository;
        }

        private string GetDefaultSql()
        {
            return @"
             SELECT RankingQueues.*,Tournaments.*,TournamentTeams.*,Players.*
             FROM RankingQueues

             INNER JOIN Tournaments
             ON Tournaments.Id = RankingQueues.TournamentId

             INNER JOIN TournamentTeams
             ON TournamentTeams.Id = RankingQueues.TeamId

             INNER JOIN Players
             ON Players.Id = TournamentTeams.TeamId

             WHERE 1 = 1
             AND RankingQueues.IsDeleted = FALSE
             AND Tournaments.IsDeleted = FALSE 
             AND TournamentTeams.IsDeleted = FALSE 
             AND Players.IsDeleted = FALSE 
             AND Tournaments.FinishDate is null
             ";
        }


        public Task<IEnumerable<SessionQueueEntry>> GetByTournamentIdOrderByCreateDate(Guid Id)
            => _baseRepository.GetAsync<SessionQueueEntry, RankingSession, SessionParticipant, Player>(GetDefaultSql() + " AND Tournaments.UUId = @Id ORDER BY RankingQueues.CreateDate ASC", SQLMapPlayer(), new { Id });

        public Task<SessionQueueEntry> InsertAsync(SessionQueueEntry entity) => _baseRepository.InsertAsync<SessionQueueEntry>(entity);

        public Task<bool> DeleteAsync(SessionQueueEntry entity) => _baseRepository.DeleteAsync<SessionQueueEntry>(entity);

        private Func<SessionQueueEntry, RankingSession, SessionParticipant, Player, SessionQueueEntry> SQLMapPlayer()
        {
            var dic = new Dictionary<long, SessionQueueEntry>();
            return (queue, Tour, team, player) =>
            {
                if (dic.TryGetValue(queue.Id, out var existingqueue))
                {
                    queue = existingqueue;
                }
                else
                {
                    queue.SetTournament(Tour);
                    team.SetTeam(player);
                    queue.SetTeam(team);
                    dic.Add(queue.Id, queue);
                }

                return queue;
            };

        }

    }
}
