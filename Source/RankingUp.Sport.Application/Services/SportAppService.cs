using AutoMapper;
using RankingUp.Domain.Common;
using RankingUp.Application.Common.Responses;
using RankingUp.Sport.Application.ViewModels;
using RankingUp.Sport.Domain.Repositories;

namespace RankingUp.Sport.Application.Services
{
    public class SportAppService : ISportAppService
    {

        private readonly ISportsRepository _sportsRepository;
        private readonly IMapper _mapper;

        public SportAppService(ISportsRepository sportsRepository, IMapper mapper)
        {
            _sportsRepository = sportsRepository;
            _mapper = mapper;
        }

        public async Task<RequestResponse<IEnumerable<SportViewModel>>> GetAllSports()
        {
            return new RequestResponse<IEnumerable<SportViewModel>>(
                this._mapper.Map<IEnumerable<SportViewModel>>(await _sportsRepository.GetAll())
                , new Notifiable());
        }

        public async Task<RequestResponse<SportViewModel>> GetSportById(Guid Id)
        {
            return new RequestResponse<SportViewModel>(
                this._mapper.Map<SportViewModel>(await _sportsRepository.GetById(Id))
                , new Notifiable());
        }
    }
}
