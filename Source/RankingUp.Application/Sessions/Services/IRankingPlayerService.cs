using RankingUp.Application.Common.Responses;
using RankingUp.Application.Sessions.ViewModels;

namespace RankingUp.Application.Sessions.Services
{
    public interface IRankingPlayerService
    {

        Task<RequestResponse<IEnumerable<RankingPlayerViewModel>>> GetPlayers(Guid RankingId);
        Task<RequestResponse<IEnumerable<RankingPlayerQueueViewModel>>> GetPlayersOnQueue(Guid RankingId);

        Task<RequestResponse<RankingPlayerViewModel>> AddPlayerQuickly(RankingAddPlayerQuicklyViewModel model);
        Task<RequestResponse<RankingPlayerViewModel>> AddPlayer(RankingPlayerViewModel model);
        Task<NoContentResponse> RemovePlayer(Guid sessionId, Guid participantId, int UserId);
    }
}
