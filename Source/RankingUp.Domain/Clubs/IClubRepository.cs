using RankingUp.Domain.Common.Repositories;

namespace RankingUp.Domain.Clubs
{
    public interface IClubRepository : IInsertRepository<Club>, IUpdateRepository<Club>, IDeleteRepository<Club>, IGetRepository<Club>
    {

        Task<IEnumerable<Club>> GetClubsBySportId(Guid Id);
        Task<IEnumerable<Club>> GetClubs(Guid[] Id);
        Task<IEnumerable<Club>> GetClubAndSportId(Guid ClubId, Guid SportId);

        Task<IEnumerable<Club>> GetAll();


    }
}
