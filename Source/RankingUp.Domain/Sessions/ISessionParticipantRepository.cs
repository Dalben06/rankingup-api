using RankingUp.Domain.Common.Repositories;

namespace RankingUp.Domain.Sessions
{
    public interface ISessionParticipantRepository : IGetRepository<SessionParticipant>, IInsertRepository<SessionParticipant>, IDeleteRepository<SessionParticipant>
    {
        Task<IEnumerable<SessionParticipant>> GetAllByTournament(Guid Id);
    }
}
