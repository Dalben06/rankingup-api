using RankingUp.Application.Common.Responses;
using RankingUp.Application.Players.ViewModels;

namespace RankingUp.Application.Players.Services
{
    public interface IPlayerAppService
    {
        Task<RequestResponse<IEnumerable<PlayerViewModel>>> GetPlayers();
        Task<RequestResponse<IEnumerable<PlayerViewModel>>> GetPlayersFromClubId(Guid Id);
        Task<RequestResponse<PlayerViewModel>> GetPlayer(Guid Id);
        Task<RequestResponse<PlayerViewModel>> CreatePlayer(PlayerCreateViewModel model);
        Task<RequestResponse<PlayerViewModel>> UpdatePlayer(PlayerViewModel model);
        Task<RequestResponse<PlayerSportViewModel>> AddSport(PlayerSportViewModel model);
        Task<NoContentResponse> RemoveSport(Guid playerId, Guid sportId, int UserId);
        Task<RequestResponse<PlayerClubViewModel>> AddClub(PlayerClubViewModel model);
        Task<NoContentResponse> RemoveClub(Guid playerId, Guid clubId, int UserId);

    }
}
