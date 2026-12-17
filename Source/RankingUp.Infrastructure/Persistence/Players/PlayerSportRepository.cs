using RankingUp.Domain.Players;
using RankingUp.Domain.Sports;

namespace RankingUp.Infrastructure.Persistence.Players
{
    public class PlayerSportRepository : IPlayerSportRepository
    {
        private readonly IBaseRepository _baseRepository;

        public PlayerSportRepository(IBaseRepository baseRepository)
        {
            _baseRepository = baseRepository;
        }

        private string GetDefaultSql()
        {
            return $@"
             SELECT 

             PlayerSports.*

             {FROM()}
             ";
        }

        private string FROM()
        {
            return @"
             FROM PlayerSports

             INNER JOIN Players
             ON Players.Id = PlayerSports.PlayerId
             AND Players.IsDeleted = FALSE 

             INNER JOIN Sports
             ON Sports.Id = PlayerSports.SportId

             WHERE 1 = 1
             AND PlayerSports.IsDeleted = FALSE

            ";
        }

        public Task<PlayerSport?> GetById(Guid Id) => _baseRepository.GetByIdAsync<PlayerSport>(GetDefaultSql(), Id);
        public async Task<PlayerSport?> GetById(int Id) => await _baseRepository.GetByIdAsync<PlayerSport>(GetDefaultSql(), Id);
        public Task<PlayerSport> InsertAsync(PlayerSport entity) => _baseRepository.InsertAsync<PlayerSport>(entity);
        public Task<bool> UpdateAsync(PlayerSport entity) => _baseRepository.UpdateAsync<PlayerSport>(entity);
        public Task<bool> DeleteAsync(PlayerSport entity) => _baseRepository.DeleteAsync<PlayerSport>(entity);

        public Task<IEnumerable<Sport>> GetSportsFromPlayer(Guid Id)
        {
            var SQL = $@" SELECT Sports.*  {FROM()} AND Players.UUId = @Id";
            return _baseRepository.GetAsync<Sport>(SQL, new { Id });
        }

        public async Task<PlayerSport?> GetPlayerAndSportId(Guid PlayerId, Guid SportId)
        {
            var result = await _baseRepository.GetAsync<PlayerSport>(GetDefaultSql() + " AND Players.UUId = @PlayerId AND  Sports.UUId = @SportId", new { PlayerId, SportId });
            return result == null ? null : result.FirstOrDefault();

        }
    }
}
