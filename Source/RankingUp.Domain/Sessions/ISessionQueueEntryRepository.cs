using RankingUp.Domain.Common.Repositories;

namespace RankingUp.Domain.Sessions
{
    public interface ISessionQueueEntryRepository : IInsertRepository<SessionQueueEntry>, IDeleteRepository<SessionQueueEntry>
    {
        Task<IEnumerable<SessionQueueEntry>> GetByTournamentIdOrderByCreateDate(Guid Id);

    }
}
