using RankingUp.Domain.Clubs;
using RankingUp.Domain.Players;

namespace RankingUp.Infrastructure.Persistence.Players
{
    public class PlayerClubRepository : IPlayerClubRepository
    {

        private readonly IBaseRepository _baseRepository;

        public PlayerClubRepository(IBaseRepository baseRepository)
        {
            _baseRepository = baseRepository;
        }
        private string GetDefaultSql()
        {
            return $@"
             SELECT 

             PlayerClubs.*

             {FROM()}
             ";
        }

        private string FROM()
        {
            return @"
             FROM PlayerClubs

             INNER JOIN Players
             ON Players.Id = PlayerClubs.PlayerId
             AND Players.IsDeleted = FALSE 

             INNER JOIN Clubs
             ON Clubs.Id = PlayerClubs.ClubId
             AND Clubs.IsDeleted = FALSE

             WHERE 1 = 1
             AND PlayerClubs.IsDeleted = FALSE

            ";
        }


        public Task<PlayerClub?> GetById(Guid Id) => _baseRepository.GetByIdAsync<PlayerClub>(GetDefaultSql(), Id);
        public async Task<PlayerClub?> GetById(int Id) => await _baseRepository.GetByIdAsync<PlayerClub>(GetDefaultSql(), Id);
        public Task<IEnumerable<PlayerClub>> GetPlayerFromClub(Guid Id) => _baseRepository.GetAsync<PlayerClub>(GetDefaultSql() + " AND  Clubs.UUId = @Id ", new { Id });
        public Task<PlayerClub> InsertAsync(PlayerClub entity) => _baseRepository.InsertAsync<PlayerClub>(entity);
        public Task<bool> UpdateAsync(PlayerClub entity) => _baseRepository.UpdateAsync<PlayerClub>(entity);
        public Task<bool> DeleteAsync(PlayerClub entity) => _baseRepository.DeleteAsync<PlayerClub>(entity);

        public Task<IEnumerable<Club>> GetClubsFromPlayer(Guid Id)
        {
            var SQL = $@" SELECT Clubs.*  {FROM()} AND Players.UUId = @Id";
            return _baseRepository.GetAsync<Club>(SQL, new { Id });
        }

        public Task<IEnumerable<Player>> GetPlayersFromClub(Guid Id)
        {
            var SQL = $@" SELECT players.*  {FROM()} AND Clubs.UUId = @Id";
            return _baseRepository.GetAsync<Player>(SQL, new { Id });
        }

        public async Task<Player?> GetPlayerAndClubId(int ClubId, int PlayerId)
        {
            var SQL = $@" SELECT players.*  {FROM()} AND Clubs.Id = @ClubId AND players.Id = @PlayerId";
            return (await _baseRepository.GetAsync<Player>(SQL, new { ClubId, PlayerId })).FirstOrDefault();
        }

        public async Task<PlayerClub?> GetPlayersAndClubId(Guid PlayerId, Guid ClubId)
        {
            var result = await _baseRepository.GetAsync<PlayerClub>(GetDefaultSql() + " AND Clubs.UUId = @ClubId AND Players.UUId = @PlayerId", new { PlayerId, ClubId });
            return result == null ? null : result.FirstOrDefault();
        }


    }
}
