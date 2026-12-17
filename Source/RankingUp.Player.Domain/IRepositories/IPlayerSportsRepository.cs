using RankingUp.Domain.Common.Repositories;
using RankingUp.Player.Domain.Entities;
using RankingUp.Domain.Sports;

namespace RankingUp.Player.Domain.IRepositories
{
    public interface IPlayerSportsRepository : IInsertRepository<PlayerSports>, IUpdateRepository<PlayerSports>
        , IDeleteRepository<PlayerSports>, IGetRepository<PlayerSports>
    {
        Task<IEnumerable<Sport>> GetSportsFromPlayer(Guid Id);
        Task<PlayerSports> GetPlayerAndSportId(Guid PlayerId, Guid SportId);

    }
}
