using RankingUp.Application.Common.Responses;
using RankingUp.Application.Matches.ViewModels;
using RankingUp.Application.Sessions.ViewModels;

namespace RankingUp.Application.Sessions.Services
{
    public interface IRankingGameService
    {
        Task<RequestResponse<IEnumerable<RankingGameDetailViewModel>>> GetGames(Guid RankingId, bool? IsFinished);
        Task<RequestResponse<IEnumerable<RankingTeamViewModel>>> GetRankingPlayers(Guid RankingId);
        Task<RequestResponse<RankingGameDetailViewModel>> CreateGameUsingQueue(Guid TournamentId, int UseId);
        Task<RequestResponse<RankingGameDetailViewModel>> CreateGame(RankingCreateGameViewModel model);
        Task<RequestResponse<RankingGameDetailViewModel>> UpdateGame(RankingGameDetailViewModel model);

    }
}
