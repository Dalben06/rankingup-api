using RankingUp.Domain.Common.Repositories;

namespace RankingUp.Domain.Clubs
{
    public interface IClubSportRepository : IInsertRepository<ClubSport>, IUpdateRepository<ClubSport>, IDeleteRepository<ClubSport>, IGetRepository<ClubSport>
    {
        Task<IEnumerable<ClubSport>> GetSportFromClubId(Guid clubId);
    }
}
