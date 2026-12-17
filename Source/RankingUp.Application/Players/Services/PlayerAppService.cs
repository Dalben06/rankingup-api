using RankingUp.Application.Common.Responses;
using RankingUp.Application.Players.Mappings;
using RankingUp.Application.Players.ViewModels;
using RankingUp.Domain.Clubs;
using RankingUp.Domain.Common;
using RankingUp.Domain.Players;
using RankingUp.Domain.Sports;
using System.Transactions;

namespace RankingUp.Application.Players.Services
{
    public class PlayerAppService : IPlayerAppService
    {
        private readonly IPlayerRepository _playerRepository;
        private readonly IPlayerSportRepository _playerSportsRepository;
        private readonly IPlayerClubRepository _playerClubsRepository;
        private readonly IClubRepository _clubRepository;
        private readonly ISportRepository _sportRepository;

        public PlayerAppService(IPlayerRepository playerRepository, IPlayerSportRepository playerSportsRepository, IPlayerClubRepository playerClubsRepository
            , IClubRepository clubRepository, ISportRepository sportRepository)
        {
            _playerRepository = playerRepository;
            _playerSportsRepository = playerSportsRepository;
            _playerClubsRepository = playerClubsRepository;
            _clubRepository = clubRepository;
            _sportRepository = sportRepository;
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

            if (playerModel.ClubUUId != Guid.Empty)
                club = await _clubRepository.GetById(playerModel.ClubUUId);

            if (playerModel.SportUUId != Guid.Empty)
                sport = await _sportRepository.GetById(playerModel.SportUUId);
            else if (club is not null && club.Sports is not null && club.Sports.Any())
                sport = club.Sports.FirstOrDefault();



            if (noticable.Valid)
            {
                using (var scope = new TransactionScope(TransactionScopeOption.Required, TransactionScopeAsyncFlowOption.Enabled))
                {
                    player = await _playerRepository.InsertAsync(player);
                    if (club is not null)
                        await _playerClubsRepository.InsertAsync(new PlayerClub(true, player.CreatePersonId, club, player));

                    if (sport is not null)
                        await _playerSportsRepository.InsertAsync(new PlayerSport(true, player.CreatePersonId, sport, player));

                    scope.Complete();
                }
                return Response((await _playerRepository.GetById(player.Id))?.ToViewModel(), noticable);
            }
            return new RequestResponse<PlayerViewModel>(noticable);
        }


        public async Task<RequestResponse<PlayerViewModel>> UpdatePlayer(PlayerViewModel model)
        {
            var noticable = new Notifiable();
            var player = model.ToEntity();
            var orig = await _playerRepository.GetById(player.UUId);

            if (orig is null)
                noticable.AddNotification("Jogador não encontrado!");


            noticable.AddNotifications(player.Notifications);
            if (noticable.Valid && orig is not null)
            {
                player.Id = orig.Id;
                using (var scope = new TransactionScope(TransactionScopeOption.Required, TransactionScopeAsyncFlowOption.Enabled))
                {
                    await _playerRepository.UpdateAsync(player);
                    scope.Complete();
                }
                return Response((await _playerRepository.GetById(player.UUId))?.ToViewModel(), noticable);
            }
            return new RequestResponse<PlayerViewModel>(noticable);
        }

        public async Task<RequestResponse<PlayerSportViewModel>> AddSport(PlayerSportViewModel model)
        {
            var noticable = new Notifiable();
            PlayerSportViewModel? viewModel = new();
            var player = await _playerRepository.GetById(model.PlayerUUId);
            if (player is null) throw new BusinessRuleException("Jogador não encontrado!");

            var sport = await _sportRepository.GetById(model.SportUUId);
            if (sport is null) throw new BusinessRuleException("Esporte não encontrado!");

            var exist = await _playerSportsRepository.GetPlayerAndSportId(model.PlayerUUId, model.SportUUId);
            if (exist is not null) throw new BusinessRuleException("Esporte já registrado no Jogador!");

            if (noticable.Valid)
            {
                PlayerSport result;
                using (var scope = new TransactionScope(TransactionScopeOption.Required, TransactionScopeAsyncFlowOption.Enabled))
                {
                    result = await _playerSportsRepository.InsertAsync(new PlayerSport(true, model.UserId, sport, player));
                    scope.Complete();
                }
                viewModel = (await _playerSportsRepository.GetById(result.UUId))?.ToViewModel();
            }
            return Response(viewModel, noticable);
        }

        public async Task<NoContentResponse> RemoveSport(Guid Id, int UserId)
        {
            var noticable = new Notifiable();
            var orig = await _playerSportsRepository.GetById(Id);

            if (orig is null)
                throw new BusinessRuleException("Esporte do Jogador não encontrado!");

            orig.Disable(UserId);
            if (noticable.Valid)
            {
                using (var scope = new TransactionScope(TransactionScopeOption.Required, TransactionScopeAsyncFlowOption.Enabled))
                {
                    await _playerSportsRepository.DeleteAsync(orig);
                    scope.Complete();
                }
            }
            return new NoContentResponse(noticable);
        }

        public async Task<RequestResponse<PlayerClubViewModel>> AddClub(PlayerClubViewModel model)
        {
            var noticable = new Notifiable();
            PlayerClubViewModel? viewModel = new();
            var player = await _playerRepository.GetById(model.PlayerUUId);
            if (player is null) throw new BusinessRuleException("Jogador não encontrado!");

            var club = await _clubRepository.GetById(model.ClubUUId);
            if (club is null) throw new BusinessRuleException("Clube não encontrado!");

            var exist = await _playerClubsRepository.GetPlayersAndClubId(model.PlayerUUId, model.ClubUUId);
            if (exist is not null) throw new BusinessRuleException("Jogador já cadastro ao Clube!");


            if (noticable.Valid)
            {
                PlayerClub result;
                using (var scope = new TransactionScope(TransactionScopeOption.Required, TransactionScopeAsyncFlowOption.Enabled))
                {
                    result = await _playerClubsRepository.InsertAsync(new PlayerClub(true, model.UserId, club, player));
                    scope.Complete();
                }
                viewModel = (await _playerClubsRepository.GetById(result.UUId))?.ToViewModel();
            }
            return Response(viewModel, noticable);
        }

        public async Task<NoContentResponse> RemoveClub(Guid Id, int UserId)
        {
            var noticable = new Notifiable();
            var orig = await _playerClubsRepository.GetById(Id);

            if (orig is null)
                throw new BusinessRuleException("Clube do Jogador não encontrado!");

            orig.Disable(UserId);
            if (noticable.Valid)
            {
                using (var scope = new TransactionScope(TransactionScopeOption.Required, TransactionScopeAsyncFlowOption.Enabled))
                {
                    await _playerClubsRepository.DeleteAsync(orig);
                    scope.Complete();
                }
            }
            return new NoContentResponse(noticable);
        }

        /// <remarks>A model that was not found gives a response without data.</remarks>
        private static RequestResponse<T> Response<T>(T? model, Notifiable notifiable) where T : class
            => model is null ? new RequestResponse<T>(notifiable) : new RequestResponse<T>(model, notifiable);
    }
}
