using RankingUp.Domain.Clubs;
using RankingUp.Domain.Common.Repositories;

namespace RankingUp.Domain.Players
{
    public interface IPlayerClubRepository : IInsertRepository<PlayerClub>, IUpdateRepository<PlayerClub>
        , IDeleteRepository<PlayerClub>, IGetRepository<PlayerClub>
    {
        Task<IEnumerable<Club>> GetClubsFromPlayer(Guid Id);
        Task<IEnumerable<Player>> GetPlayersFromClub(Guid Id);
        Task<Player?> GetPlayerAndClubId(int ClubId, int PlayerId);
        Task<PlayerClub?> GetPlayersAndClubId(Guid PlayerId, Guid ClubId);

    }
}
