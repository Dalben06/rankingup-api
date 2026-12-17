using RankingUp.Application.Clubs.Mappings;
using RankingUp.Application.Clubs.ViewModels;
using RankingUp.Domain.Clubs;
using RankingUp.Domain.Common;
using RankingUp.Application.Common.Responses;
using RankingUp.Application.Sports.Mappings;
using RankingUp.Domain.Sports;
using System.Transactions;

namespace RankingUp.Application.Clubs.Services
{
    public class ClubAppService : IClubAppService
    {

        private readonly IClubRepository _clubRepository;
        private readonly IClubSportRepository _clubSportRepository;
        private readonly ISportRepository _sportRepository;
        public ClubAppService(IClubRepository clubRepository
                                , IClubSportRepository clubSportRepository
                                , ISportRepository sportRepository)
        {
            _clubRepository = clubRepository;
            _clubSportRepository = clubSportRepository;
            _sportRepository = sportRepository;
        }

        public async Task<RequestResponse<InicialDataViewModel>> GetInicialData()
        {
            var result = new InicialDataViewModel
            {
                Sports = (await _sportRepository.GetAll()).ToViewModels()
            };
            return new RequestResponse<InicialDataViewModel>(result, new Notifiable());
        }

        public async Task<RequestResponse<IEnumerable<ClubViewModel>>> GetAll()
        {
            return new RequestResponse<IEnumerable<ClubViewModel>>((await _clubRepository.GetAll()).ToViewModels(), new Notifiable());
        }

        public async Task<RequestResponse<ClubDetailViewModel>> GetClubById(Guid Id)
        {
            return DetailResponse(await _clubRepository.GetById(Id), new Notifiable());
        }

        public async Task<RequestResponse<IEnumerable<ClubViewModel>>> GetClubsFromSports(Guid Id)
        {
            return new RequestResponse<IEnumerable<ClubViewModel>>((await _clubRepository.GetClubsBySportId(Id)).ToViewModels(), new Notifiable());
        }

        public async Task<RequestResponse<ClubDetailViewModel>> CreateClub(CreateClubViewModel clubDetailViewModel)
        {
            var noticable = new Notifiable();
            var club = clubDetailViewModel.ToEntity();
            noticable.AddNotifications(club.Notifications);

            IEnumerable<Sport> sports = Enumerable.Empty<Sport>();
            if (clubDetailViewModel.SportsUUId.Any())
                sports = await _sportRepository.GetByIds(clubDetailViewModel.SportsUUId.ToArray());

            if (noticable.Valid)
            {
                using (var scope = new TransactionScope(TransactionScopeOption.Required, TransactionScopeAsyncFlowOption.Enabled))
                {
                    club = await _clubRepository.InsertAsync(club);
                    if (sports.Any())
                    {
                        foreach (var sport in sports)
                            await _clubSportRepository.InsertAsync(new ClubSport(club.Id, sport.Id, club.CreatePersonId));
                    }
                    scope.Complete();
                }
                return DetailResponse(await _clubRepository.GetById(club.UUId), noticable);
            }
            return new RequestResponse<ClubDetailViewModel>(noticable);
        }

        public async Task<RequestResponse<ClubDetailViewModel>> UpdateClub(ClubDetailViewModel clubDetailViewModel)
        {
            var noticable = new Notifiable();
            var club = clubDetailViewModel.ToEntity();
            var orig = await _clubRepository.GetById(club.UUId);

            if (orig is null)
                noticable.AddNotification("Clube não encontrado!");

            club.Validate();
            noticable.AddNotifications(club.Notifications);

            if (orig is not null && noticable.Valid)
            {
                club.Id = orig.Id;
                using (var scope = new TransactionScope(TransactionScopeOption.Required, TransactionScopeAsyncFlowOption.Enabled))
                {
                    await _clubRepository.UpdateAsync(club);
                    scope.Complete();
                }
                return DetailResponse(await _clubRepository.GetById(club.UUId), noticable);
            }
            return new RequestResponse<ClubDetailViewModel>(noticable);
        }

        public async Task<NoContentResponse> DisableClub(Guid Id, int UserId)
        {
            var noticable = new Notifiable();
            var orig = await _clubRepository.GetById(Id);

            if (orig is null)
                throw new BusinessRuleException("Clube não encontrado!");

            orig.Disable(UserId);

            if (noticable.Valid)
            {
                var sports = (await this._clubSportRepository.GetSportFromClubId(Id)).Select(x => { x.Disable(UserId); return x; });
                using (var scope = new TransactionScope(TransactionScopeOption.Required, TransactionScopeAsyncFlowOption.Enabled))
                {
                    if (sports.Any())
                    {
                        foreach (var sport in sports)
                            await _clubSportRepository.DeleteAsync(sport);
                    }

                    await _clubRepository.DeleteAsync(orig);
                    scope.Complete();
                }
            }
            return new NoContentResponse(noticable);
        }

        public async Task<RequestResponse<ClubSportViewModel>> AddSportOnClub(ClubSportViewModel clubDetailViewModel)
        {
            var noticable = new Notifiable();
            var viewModel = new ClubSportViewModel();


            var club = await _clubRepository.GetById(clubDetailViewModel.ClubUUId);
            if (club is null)
                throw new BusinessRuleException("Clube não encontrado!");

            var sport = await _sportRepository.GetById(clubDetailViewModel.SportUUId);
            if (sport is null)
                throw new BusinessRuleException("Esporte não encontrado!");

            var exist = await _clubRepository.GetClubAndSportId(clubDetailViewModel.ClubUUId, clubDetailViewModel.SportUUId);
            if (exist != null && exist.Any())
                throw new BusinessRuleException("Esporte ja cadastrado!");

            if (noticable.Valid)
            {
                ClubSport result;
                using (var scope = new TransactionScope(TransactionScopeOption.Required, TransactionScopeAsyncFlowOption.Enabled))
                {
                    result = await _clubSportRepository.InsertAsync(new ClubSport(club.Id, sport.Id, clubDetailViewModel.UserId));
                    scope.Complete();
                }
                var inserted = await _clubSportRepository.GetById(result.UUId);
                if (inserted is null)
                    return new RequestResponse<ClubSportViewModel>(noticable);

                viewModel = inserted.ToViewModel();
            }
            return new RequestResponse<ClubSportViewModel>(viewModel, noticable);
        }


        public async Task<NoContentResponse> RemoveSportOnClub(Guid Id, int UserId)
        {
            var noticable = new Notifiable();
            var orig = await _clubSportRepository.GetById(Id);

            if (orig is null)
                throw new BusinessRuleException("Esporte do Clube não encontrado!");

            orig.Disable(UserId);
            if (noticable.Valid)
            {

                using (var scope = new TransactionScope(TransactionScopeOption.Required, TransactionScopeAsyncFlowOption.Enabled))
                {

                    await _clubSportRepository.DeleteAsync(orig);


                    scope.Complete();
                }
            }
            return new NoContentResponse(noticable);
        }

        private static RequestResponse<ClubDetailViewModel> DetailResponse(Club? club, Notifiable notifiable)
            => club is null
                ? new RequestResponse<ClubDetailViewModel>(notifiable)
                : new RequestResponse<ClubDetailViewModel>(club.ToDetailViewModel(), notifiable);
    }
}
