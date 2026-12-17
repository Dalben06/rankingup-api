using RankingUp.Application.Common.Responses;
using RankingUp.Application.Sports.ViewModels;

namespace RankingUp.Application.Sports.Services
{
    public interface ISportAppService
    {

        Task<RequestResponse<IEnumerable<SportViewModel>>> GetAllSports();
        Task<RequestResponse<SportViewModel>> GetSportById(Guid Id);

    }
}
