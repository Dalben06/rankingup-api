using RankingUp.Domain.Matches;
using RankingUp.Domain.Sessions;
using RankingUp.Domain.Players;

namespace RankingUp.Infrastructure.Persistence.Matches
{
    public sealed class MatchRepository : IMatchRepository
    {

        private readonly IBaseRepository _baseRepository;

        public MatchRepository(IBaseRepository baseRepository)
        {
            _baseRepository = baseRepository;
        }

        // Todo verificar quando tiver o Times
        private string GetDefaultSql()
        {
            return @"
             SELECT TournamentGames.*, TeamOne.*,PlayerOne.*,TeamTwo.*, PlayerTwo.*, Tournaments.*
             FROM TournamentGames

             INNER JOIN Tournaments 
             ON Tournaments.Id = TournamentGames.TournamentId
             AND Tournaments.IsDeleted = FALSE

             INNER JOIN TournamentTeams as TeamOne
             ON TeamOne.Id = TournamentGames.TeamOneId
             AND TeamOne.IsDeleted = FALSE

             INNER JOIN Players as PlayerOne
             ON PlayerOne.Id = TeamOne.TeamId
             AND PlayerOne.IsDeleted = FALSE

             INNER JOIN TournamentTeams as TeamTwo
             ON TeamTwo.Id = TournamentGames.TeamTwoId
             AND TeamTwo.IsDeleted = FALSE

             INNER JOIN Players as PlayerTwo
             ON PlayerTwo.Id = TeamTwo.TeamId
             AND PlayerTwo.IsDeleted = FALSE

             WHERE 1 = 1
             AND TournamentGames.IsDeleted = FALSE

             ";
        }


        public Task<IEnumerable<Match>> GetAllGamesByTournamentId(Guid Id)
            => _baseRepository.GetAsync<Match, SessionParticipant, Player, SessionParticipant, Player, RankingSession>(GetDefaultSql() + " AND Tournaments.UUId = @Id ORDER BY TournamentGames.Id DESC", SQLMap(), new { Id });

        public async Task<Match?> GetGameNotFinishByTeamAndTournamentId(Guid tour, Guid teamId)
        {
            var SQL = GetDefaultSql() + @"  AND TournamentGames.IsFinished = FALSE AND Tournaments.UUId = @tour
            AND ( TeamTwo.UUId = @teamId OR TeamOne.UUId = @teamId )
            ";

            return (await _baseRepository.GetAsync<Match, SessionParticipant, Player, SessionParticipant, Player, RankingSession>(SQL, SQLMap(), new { tour, teamId }))?.FirstOrDefault();
        }

        public Task<IEnumerable<Match>> GetGameNotFinishTournamentId(Guid tour)
        {
            var SQL = GetDefaultSql() + @"  AND TournamentGames.IsFinished = FALSE AND Tournaments.UUId = @tour ";

            return _baseRepository.GetAsync<Match, SessionParticipant, Player, SessionParticipant, Player, RankingSession>(SQL, SQLMap(), new { tour });
        }

        public Task<Match?> GetById(Guid Id) => _baseRepository.GetByIdAsync<Match, SessionParticipant, Player, SessionParticipant, Player, RankingSession>(GetDefaultSql(), Id, SQLMap());
        public Task<Match?> GetById(int Id) => _baseRepository.GetByIdAsync<Match, SessionParticipant, Player, SessionParticipant, Player, RankingSession>(GetDefaultSql(), Id, SQLMap());
        public Task<Match> InsertAsync(Match entity) => _baseRepository.InsertAsync<Match>(entity);
        public Task<bool> UpdateAsync(Match entity) => _baseRepository.UpdateAsync<Match>(entity);
        public Task<bool> DeleteAsync(Match entity) => _baseRepository.DeleteAsync<Match>(entity);

        private Func<Match, SessionParticipant, Player, SessionParticipant, Player, RankingSession, Match> SQLMap()
        {
            var dic = new Dictionary<long, Match>();
            return (game, teamOne, playerOne, teamTwo, playerTwo, tournament) =>
            {
                if (dic.TryGetValue(game.Id, out var existingGame))
                {
                    game = existingGame;
                }
                else
                {
                    teamOne.SetTeam(playerOne);
                    teamTwo.SetTeam(playerTwo);
                    game.SetTeamOne(teamOne);
                    game.SetTeamTwo(teamTwo);
                    game.SetTournament(tournament);
                    dic.Add(game.Id, game);
                }

                return game;
            };

        }


    }
}
