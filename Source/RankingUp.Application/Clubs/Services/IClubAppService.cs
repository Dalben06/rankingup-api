using RankingUp.Application.Clubs.ViewModels;
using RankingUp.Application.Common.Responses;

namespace RankingUp.Application.Clubs.Services
{
    public interface IClubAppService
    {
        Task<RequestResponse<InicialDataViewModel>> GetInicialData();
        Task<RequestResponse<IEnumerable<ClubViewModel>>> GetAll();
        Task<RequestResponse<IEnumerable<ClubViewModel>>> GetClubsFromSports(Guid Id);
        Task<RequestResponse<ClubDetailViewModel>> GetClubById(Guid Id);
        Task<RequestResponse<ClubDetailViewModel>> CreateClub(CreateClubViewModel clubDetailViewModel);
        Task<RequestResponse<ClubDetailViewModel>> UpdateClub(ClubDetailViewModel clubDetailViewModel);
        Task<NoContentResponse> DisableClub(Guid Id, int UserId);
        Task<RequestResponse<ClubSportViewModel>> AddSportOnClub(ClubSportViewModel clubDetailViewModel);
        Task<NoContentResponse> RemoveSportOnClub(Guid Id, int UserId);


    }
}
