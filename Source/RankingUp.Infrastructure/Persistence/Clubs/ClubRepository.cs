using RankingUp.Domain.Clubs;
using RankingUp.Domain.Sports;

namespace RankingUp.Infrastructure.Persistence.Clubs
{
    public class ClubRepository : IClubRepository
    {
        private readonly IBaseRepository _baseRepository;

        public ClubRepository(IBaseRepository baseRepository)
        {
            _baseRepository = baseRepository;
        }

        private string GetDefaultSql()
        {
            return @"
             SELECT Clubs.*, Sports.*
             FROM Clubs

             LEFT JOIN ClubSports 
             ON ClubSports.ClubId = Clubs.Id
             AND ClubSports.IsDeleted = FALSE

             LEFT JOIN Sports
             ON Sports.Id = ClubSports.SportId

             WHERE 1 = 1
             AND Clubs.IsDeleted = FALSE
             ";
        }

        public Task<Club?> GetById(Guid Id) => this._baseRepository.GetByIdAsync<Club, Sport>(GetDefaultSql(), Id, SQLMap());
        public Task<Club?> GetById(int Id) => this._baseRepository.GetByIdAsync<Club, Sport>(GetDefaultSql(), Id, SQLMap());
        public Task<IEnumerable<Club>> GetClubs(Guid[] Id) => this._baseRepository.GetAsync<Club, Sport>(GetDefaultSql() + " AND Clubs.UUId = ANY(@Id)", SQLMap(), new { Id });
        public Task<IEnumerable<Club>> GetAll() => this._baseRepository.GetAsync<Club, Sport>(GetDefaultSql(), SQLMap());
        public Task<Club> InsertAsync(Club club) => this._baseRepository.InsertAsync<Club>(club);
        public Task<bool> UpdateAsync(Club entity) => this._baseRepository.UpdateAsync<Club>(entity);
        public Task<bool> DeleteAsync(Club entity) => this._baseRepository.DeleteAsync<Club>(entity);
        public Task<IEnumerable<Club>> GetClubsBySportId(Guid Id)
           => _baseRepository.GetAsync<Club, Sport>(GetDefaultSql() + " AND Sports.UUId = @Id", SQLMap(), new { Id });

        public Task<IEnumerable<Club>> GetClubAndSportId(Guid ClubId, Guid SportId)
        {
            var SQL = @"
                 SELECT Clubs.*, Sports.*
                 FROM Clubs

                 INNER JOIN ClubSports 
                 ON ClubSports.ClubId = Clubs.Id
                 AND ClubSports.IsDeleted = FALSE

                 INNER JOIN Sports
                 ON Sports.Id = ClubSports.SportId

                 WHERE 1 = 1
                 AND Clubs.IsDeleted = FALSE
                 AND Sports.UUId = @SportId 
                  AND Clubs.UUId = @ClubId
                ";
            return _baseRepository.GetAsync<Club, Sport>(SQL, SQLMap(), new { ClubId, SportId });
        }

        private Func<Club, Sport?, Club> SQLMap()
        {
            var dic = new Dictionary<long, Club>();
            return (Club, Sport) =>
            {
                if (dic.TryGetValue(Club.Id, out var existingClub))
                    Club = existingClub;
                else
                    dic.Add(Club.Id, Club);

                if (Club.Sports == null)
                    Club.Sports = new List<Sport>();

                if (Sport is not null && !Club.Sports.Any(x => x.Id == Sport.Id))
                    Club.Sports.Add(Sport);
                return Club;
            };

        }


    }
}
