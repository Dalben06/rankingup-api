using RankingUp.Application.Common.Responses;
using RankingUp.Application.Sports.Mappings;
using RankingUp.Application.Sports.ViewModels;
using RankingUp.Domain.Common;
using RankingUp.Domain.Sports;

namespace RankingUp.Application.Sports.Services
{
    public class SportAppService : ISportAppService
    {

        private readonly ISportRepository _sportRepository;

        public SportAppService(ISportRepository sportRepository)
        {
            _sportRepository = sportRepository;
        }

        public async Task<RequestResponse<IEnumerable<SportViewModel>>> GetAllSports()
        {
            return new RequestResponse<IEnumerable<SportViewModel>>(
                (await _sportRepository.GetAll()).ToViewModels()
                , new Notifiable());
        }

        public async Task<RequestResponse<SportViewModel>> GetSportById(Guid Id)
        {
            var sport = await _sportRepository.GetById(Id);
            if (sport is null)
                return new RequestResponse<SportViewModel>(new Notifiable());

            return new RequestResponse<SportViewModel>(sport.ToViewModel(), new Notifiable());
        }
    }
}
