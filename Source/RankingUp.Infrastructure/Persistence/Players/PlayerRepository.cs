using RankingUp.Domain.Clubs;
using RankingUp.Domain.Players;
using RankingUp.Domain.Sports;

namespace RankingUp.Infrastructure.Persistence.Players
{
    public class PlayerRepository : IPlayerRepository
    {
        private readonly IBaseRepository _baseRepository;

        public PlayerRepository(IBaseRepository baseRepository)
        {
            _baseRepository = baseRepository;
        }
        private string GetDefaultSql()
        {
            return @"
             SELECT 
                Players.*,
                Sports.*,
                Clubs.*
             FROM Players

             LEFT JOIN PlayerClubs
             ON Players.Id = PlayerClubs.PlayerId
             AND PlayerClubs.IsDeleted = FALSE

             LEFT JOIN PlayerSports
             ON Players.Id = PlayerSports.PlayerId
             AND PlayerSports.IsDeleted = FALSE

             LEFT JOIN Sports
             ON Sports.Id = PlayerSports.SportId

             LEFT JOIN Clubs
             ON Clubs.Id = PlayerClubs.ClubId
             AND Clubs.IsDeleted = FALSE

             WHERE 1 = 1
             AND Players.IsDeleted = FALSE 
             ";
        }

        public Task<IEnumerable<Player>> GetAll() => _baseRepository.GetAsync<Player, Sport, Club>(GetDefaultSql(), SQLMap());
        public Task<Player?> GetById(Guid Id) => _baseRepository.GetByIdAsync<Player, Sport, Club>(GetDefaultSql(), Id, SQLMap());
        public Task<Player?> GetById(int Id) => _baseRepository.GetByIdAsync<Player, Sport, Club>(GetDefaultSql(), Id, SQLMap());
        public Task<Player> InsertAsync(Player entity) => _baseRepository.InsertAsync<Player>(entity);
        public Task<bool> UpdateAsync(Player entity) => _baseRepository.UpdateAsync<Player>(entity);
        public Task<bool> DeleteAsync(Player entity) => _baseRepository.DeleteAsync<Player>(entity);
        private Func<Player, Sport, Club, Player> SQLMap()
        {
            var dic = new Dictionary<long, Player>();
            return (player, Sport, Clubs) =>
            {
                if (dic.TryGetValue(player.Id, out var existingplayer))
                    player = existingplayer;
                else
                    dic.Add(player.Id, player);

                if (player.Sports == null) player.Sports = new List<Sport>();

                if (player.Clubs == null) player.Clubs = new List<Club>();

                if (Sport is not null && !player.Sports.Any(x => x.Id == Sport.Id))
                    player.Sports.Add(Sport);

                if (Clubs is not null && !player.Clubs.Any(x => x.Id == Clubs.Id))
                    player.Clubs.Add(Clubs);
                return player;
            };

        }

        public async Task<Player?> GetByPhoneNumber(string phoneNumber)
        {
            var result = await _baseRepository.GetAsync<Player, Sport, Club>(GetDefaultSql() + " AND Players.Phone = @phoneNumber", SQLMap(), new { phoneNumber });
            return result.FirstOrDefault();
        }
    }
}
