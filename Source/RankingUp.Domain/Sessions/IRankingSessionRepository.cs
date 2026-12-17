using RankingUp.Domain.Common.Repositories;
using RankingUp.Domain.Common;

namespace RankingUp.Domain.Sessions
{
    public interface IRankingSessionRepository : IInsertRepository<RankingSession>, IUpdateRepository<RankingSession>
        , IDeleteRepository<RankingSession>, IGetRepository<RankingSession>
    {
        Task<IEnumerable<RankingSession>> GetAll(bool? isRanking);
        Task<Pagination<RankingSession>> GetTournamentsByFilter(TournamentFilter filter);
        Task<IEnumerable<RankingSession>> GetAllByClub(Guid isRanking);

    }
}
