using RankingUp.Domain.Common.Repositories;
using RankingUp.Domain.Sports;

namespace RankingUp.Domain.Players
{
    public interface IPlayerSportRepository : IInsertRepository<PlayerSport>, IUpdateRepository<PlayerSport>
        , IDeleteRepository<PlayerSport>, IGetRepository<PlayerSport>
    {
        Task<IEnumerable<Sport>> GetSportsFromPlayer(Guid Id);
        Task<PlayerSport?> GetPlayerAndSportId(Guid PlayerId, Guid SportId);

    }
}
