using RankingUp.Domain.Clubs;
using RankingUp.Domain.Common.Repositories;
using RankingUp.Player.Domain.Entities;

namespace RankingUp.Player.Domain.IRepositories
{
    public interface IPlayerClubsRepository : IInsertRepository<PlayerClubs>, IUpdateRepository<PlayerClubs>
        , IDeleteRepository<PlayerClubs>, IGetRepository<PlayerClubs>
    {
        Task<IEnumerable<Club>> GetClubsFromPlayer(Guid Id);
        Task<IEnumerable<Players>> GetPlayersFromClub(Guid Id);
        Task<Players> GetPlayerAndClubId(int ClubId, int PlayerId);
        Task<PlayerClubs> GetPlayersAndClubId(Guid PlayerId, Guid ClubId);

    }
}
