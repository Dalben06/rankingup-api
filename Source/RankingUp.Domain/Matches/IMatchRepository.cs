using RankingUp.Domain.Common.Repositories;

namespace RankingUp.Domain.Matches
{
    public interface IMatchRepository : IGetRepository<Match>, IUpdateRepository<Match>, IInsertRepository<Match>, IDeleteRepository<Match>
    {

        Task<IEnumerable<Match>> GetAllGamesByTournamentId(Guid Id);

        Task<Match?> GetGameNotFinishByTeamAndTournamentId(Guid tour, Guid teamId);
        Task<IEnumerable<Match>> GetGameNotFinishTournamentId(Guid tour);

    }
}
