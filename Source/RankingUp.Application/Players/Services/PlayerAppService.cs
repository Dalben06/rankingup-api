using RankingUp.Application.Common.Responses;
using RankingUp.Application.Players.Mappings;
using RankingUp.Application.Players.ViewModels;
using RankingUp.Domain.Clubs;
using RankingUp.Domain.Common;
using RankingUp.Domain.Common.Repositories;
using RankingUp.Domain.Players;
using RankingUp.Domain.Sports;

namespace RankingUp.Application.Players.Services
{
    public class PlayerAppService : IPlayerAppService
    {
        private readonly IPlayerRepository _playerRepository;
        private readonly IPlayerSportRepository _playerSportsRepository;
        private readonly IPlayerClubRepository _playerClubsRepository;
        private readonly IClubRepository _clubRepository;
        private readonly ISportRepository _sportRepository;
        private readonly IUnitOfWork _unitOfWork;

        public PlayerAppService(IPlayerRepository playerRepository, IPlayerSportRepository playerSportsRepository, IPlayerClubRepository playerClubsRepository
            , IClubRepository clubRepository, ISportRepository sportRepository, IUnitOfWork unitOfWork)
        {
            _playerRepository = playerRepository;
            _playerSportsRepository = playerSportsRepository;
            _playerClubsRepository = playerClubsRepository;
            _clubRepository = clubRepository;
            _sportRepository = sportRepository;
            _unitOfWork = unitOfWork;
        }

        public async Task<RequestResponse<PlayerViewModel>> GetPlayer(Guid Id)
        {
            return Response((await _playerRepository.GetById(Id))?.ToViewModel(), new Notifiable());
        }

        public async Task<RequestResponse<IEnumerable<PlayerViewModel>>> GetPlayers()
        {
            return new RequestResponse<IEnumerable<PlayerViewModel>>(
                (await _playerRepository.GetAll()).ToViewModels()
                , new Notifiable());
        }

        public async Task<RequestResponse<IEnumerable<PlayerViewModel>>> GetPlayersFromClubId(Guid Id)
        {
            return new RequestResponse<IEnumerable<PlayerViewModel>>(
                (await _playerClubsRepository.GetPlayersFromClub(Id)).ToViewModels()
                , new Notifiable());
        }

        public async Task<RequestResponse<PlayerViewModel>> CreatePlayer(PlayerCreateViewModel playerModel)
        {
            var noticable = new Notifiable();
            var player = playerModel.ToEntity();
            noticable.AddNotifications(player.Notifications);
            Club? club = null;
            Sport? sport = null;

            if (playerModel.ClubId != Guid.Empty)
                club = await _clubRepository.GetById(playerModel.ClubId);

            if (playerModel.SportId != Guid.Empty)
                sport = await _sportRepository.GetById(playerModel.SportId);
            else if (club is not null && club.Sports is not null && club.Sports.Any())
                sport = club.Sports.FirstOrDefault();



            if (noticable.Valid)
            {
                await _unitOfWork.BeginTransactionAsync();
                player = await _playerRepository.InsertAsync(player);
                if (club is not null)
                    await _playerClubsRepository.InsertAsync(new PlayerClub(true, player.CreatePersonId, club, player));

                if (sport is not null)
                    await _playerSportsRepository.InsertAsync(new PlayerSport(true, player.CreatePersonId, sport, player));
                await _unitOfWork.CommitAsync();
                return Response((await _playerRepository.GetById(player.Id))?.ToViewModel(), noticable);
            }
            return new RequestResponse<PlayerViewModel>(noticable);
        }


        public async Task<RequestResponse<PlayerViewModel>> UpdatePlayer(PlayerViewModel model)
        {
            var noticable = new Notifiable();
            var orig = await _playerRepository.GetById(model.Id);

            if (orig is null)
                noticable.AddNotification(PlayerErrors.NotFound);
            else
            {
                orig.Update(model.Name, model.Description, model.Phone, model.UserId);
                noticable.AddNotifications(orig.Notifications);
            }

            if (noticable.Valid && orig is not null)
            {
                await _unitOfWork.BeginTransactionAsync();
                await _playerRepository.UpdateAsync(orig);
                await _unitOfWork.CommitAsync();
                return Response((await _playerRepository.GetById(orig.UUId))?.ToViewModel(), noticable);
            }
            return new RequestResponse<PlayerViewModel>(noticable);
        }

        public async Task<RequestResponse<PlayerSportViewModel>> AddSport(PlayerSportViewModel model)
        {
            var noticable = new Notifiable();
            PlayerSportViewModel? viewModel = new();
            var player = await _playerRepository.GetById(model.PlayerId);
            if (player is null) throw new BusinessRuleException(PlayerErrors.NotFound);

            var sport = await _sportRepository.GetById(model.SportId);
            if (sport is null) throw new BusinessRuleException(SportErrors.NotFound);

            var exist = await _playerSportsRepository.GetPlayerAndSportId(model.PlayerId, model.SportId);
            if (exist is not null) throw new BusinessRuleException(PlayerErrors.SportAlreadyAdded);

            if (noticable.Valid)
            {
                PlayerSport result;
                await _unitOfWork.BeginTransactionAsync();
                result = await _playerSportsRepository.InsertAsync(new PlayerSport(true, model.UserId, sport, player));
                await _unitOfWork.CommitAsync();
                viewModel = (await _playerSportsRepository.GetById(result.UUId))?.ToViewModel();
            }
            return Response(viewModel, noticable);
        }

        public async Task<NoContentResponse> RemoveSport(Guid playerId, Guid sportId, int UserId)
        {
            var noticable = new Notifiable();
            var orig = await _playerSportsRepository.GetPlayerAndSportId(playerId, sportId);

            if (orig is null)
                throw new BusinessRuleException(PlayerErrors.SportNotAdded);

            orig.Disable(UserId);
            if (noticable.Valid)
            {
                await _unitOfWork.BeginTransactionAsync();
                await _playerSportsRepository.DeleteAsync(orig);
                await _unitOfWork.CommitAsync();
            }
            return new NoContentResponse(noticable);
        }

        public async Task<RequestResponse<PlayerClubViewModel>> AddClub(PlayerClubViewModel model)
        {
            var noticable = new Notifiable();
            PlayerClubViewModel? viewModel = new();
            var player = await _playerRepository.GetById(model.PlayerId);
            if (player is null) throw new BusinessRuleException(PlayerErrors.NotFound);

            var club = await _clubRepository.GetById(model.ClubId);
            if (club is null) throw new BusinessRuleException(ClubErrors.NotFound);

            var exist = await _playerClubsRepository.GetPlayersAndClubId(model.PlayerId, model.ClubId);
            if (exist is not null) throw new BusinessRuleException(PlayerErrors.ClubAlreadyJoined);


            if (noticable.Valid)
            {
                PlayerClub result;
                await _unitOfWork.BeginTransactionAsync();
                result = await _playerClubsRepository.InsertAsync(new PlayerClub(true, model.UserId, club, player));
                await _unitOfWork.CommitAsync();
                viewModel = (await _playerClubsRepository.GetById(result.UUId))?.ToViewModel();
            }
            return Response(viewModel, noticable);
        }

        public async Task<NoContentResponse> RemoveClub(Guid playerId, Guid clubId, int UserId)
        {
            var noticable = new Notifiable();
            var orig = await _playerClubsRepository.GetPlayersAndClubId(playerId, clubId);

            if (orig is null)
                throw new BusinessRuleException(PlayerErrors.ClubNotJoined);

            orig.Disable(UserId);
            if (noticable.Valid)
            {
                await _unitOfWork.BeginTransactionAsync();
                await _playerClubsRepository.DeleteAsync(orig);
                await _unitOfWork.CommitAsync();
            }
            return new NoContentResponse(noticable);
        }

        /// <remarks>A model that was not found gives a response without data.</remarks>
        private static RequestResponse<T> Response<T>(T? model, Notifiable notifiable) where T : class
            => model is null ? new RequestResponse<T>(notifiable) : new RequestResponse<T>(model, notifiable);
    }
}
