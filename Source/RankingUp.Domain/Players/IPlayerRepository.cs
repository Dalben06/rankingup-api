using RankingUp.Domain.Common.Repositories;

namespace RankingUp.Domain.Players
{
    public interface IPlayerRepository : IInsertRepository<Player>, IUpdateRepository<Player>
        , IDeleteRepository<Player>, IGetRepository<Player>
    {
        Task<IEnumerable<Player>> GetAll();

        Task<Player?> GetByPhoneNumber(string phoneNumber);
    }
}
