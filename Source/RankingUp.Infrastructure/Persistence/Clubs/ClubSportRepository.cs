using RankingUp.Domain.Clubs;
using RankingUp.Domain.Sports;

namespace RankingUp.Infrastructure.Persistence.Clubs
{
    public class ClubSportRepository : IClubSportRepository
    {
        private readonly IBaseRepository _baseRepository;
        public ClubSportRepository(IBaseRepository baseRepository)
        {
            _baseRepository = baseRepository;
        }

        private string GetDefaultSql()
        {
            return @" 
             SELECT 
                ClubSports.*,
                Clubs.*,
                Sports.*
             FROM ClubSports

             JOIN Clubs 
             ON Clubs.Id = ClubSports.ClubId
             AND Clubs.IsDeleted = FALSE

             JOIN Sports 
             ON Sports.Id = ClubSports.SportId
            
             WHERE 1 = 1
             AND ClubSports.IsDeleted = FALSE 
            ";
        }


        public Task<ClubSport?> GetById(Guid Id) => this._baseRepository.GetByIdAsync<ClubSport, Club, Sport>(GetDefaultSql(), Id, SQLMap());
        public Task<ClubSport?> GetById(int Id) => this._baseRepository.GetByIdAsync<ClubSport, Club, Sport>(GetDefaultSql(), Id, SQLMap());
        public Task<ClubSport> InsertAsync(ClubSport club) => this._baseRepository.InsertAsync<ClubSport>(club);
        public Task<bool> UpdateAsync(ClubSport entity) => this._baseRepository.UpdateAsync<ClubSport>(entity);
        public Task<bool> DeleteAsync(ClubSport entity) => this._baseRepository.DeleteAsync<ClubSport>(entity);
        public Task<IEnumerable<ClubSport>> GetSportFromClubId(Guid clubId)
            => this._baseRepository.GetAsync<ClubSport, Club, Sport>(GetDefaultSql() + " AND Clubs.UUId = @clubId", SQLMap(), new { clubId });


        private Func<ClubSport, Club?, Sport?, ClubSport> SQLMap()
        {
            var dic = new Dictionary<long, ClubSport>();
            return (ClubSport, Club, Sport) =>
            {
                if (dic.TryGetValue(ClubSport.Id, out var existingClub))
                    ClubSport = existingClub;
                else
                {
                    ClubSport.Club = Club;
                    ClubSport.Sport = Sport;
                    dic.Add(ClubSport.Id, ClubSport);
                }
                return ClubSport;
            };

        }
    }
}
