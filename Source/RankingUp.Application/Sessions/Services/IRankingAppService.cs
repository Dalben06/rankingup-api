using RankingUp.Application.Common.Responses;
using RankingUp.Application.Common.ViewModels;
using RankingUp.Application.Sessions.ViewModels;
using RankingUp.Domain.Sessions;

namespace RankingUp.Application.Sessions.Services
{
    public interface IRankingAppService
    {
        Task<RequestResponse<IEnumerable<RankingDetailViewModel>>> GetAllRankings();
        Task<RequestResponse<PaginationViewModel<RankingDetailViewModel>>> GetRankingByFilter(TournamentFilter filter);
        Task<RequestResponse<RankingDetailViewModel>> GetRanking(Guid Id);
        Task<RequestResponse<IEnumerable<RankingDetailViewModel>>> GetRankingsByClub(Guid ClubId);
        Task<RequestResponse<RankingDetailViewModel>> CreateRanking(RankingDetailViewModel model);
        Task<NoContentResponse> StartRanking(Guid Id, int UseId);
        Task<NoContentResponse> EndRanking(Guid Id, int UseId);
        Task<RequestResponse<RankingDetailViewModel>> UpdateRanking(RankingDetailViewModel model);
        Task<NoContentResponse> RemoveRanking(Guid Id, int UseId);
    }
}
