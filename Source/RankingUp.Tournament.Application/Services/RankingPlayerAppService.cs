using AutoMapper;
using RankingUp.Background.Service.Service;
using RankingUp.Application.Common.Messaging;
using RankingUp.Domain.Common;
using RankingUp.Application.Common.Responses;
using RankingUp.Domain.Common.Extensions;
using RankingUp.Player.Application.Services;
using RankingUp.Player.Application.ViewModel;
using RankingUp.Player.Domain.IRepositories;
using RankingUp.Tournament.Application.Interfaces;
using RankingUp.Tournament.Application.ViewModels;
using RankingUp.Tournament.Domain.Entities;
using RankingUp.Tournament.Domain.Events;
using RankingUp.Tournament.Domain.Repositories;
using System.Transactions;

namespace RankingUp.Tournament.Application.Services
{
    public class RankingPlayerAppService : IRankingPlayerService
    {
        private readonly ITournamentsRepository _tournamentsRepository;
        private readonly ITournamentTeamRepository _tournamentTeamRepository;
        private readonly ITournamentGameRepository _tournamentGameRepository;
        private readonly IPlayerRepository _playerRepository;
        private readonly IPlayerClubsRepository _playerClubsRepository;
        private readonly IRankingQueueRepository _rankingQueueRepository;
        private readonly IMapper _mapper;
        private readonly IMediatorHandler _mediatorHandler;
        private readonly IPlayerAppService _playerAppService;
        private readonly TimeProvider _timeProvider;

        public RankingPlayerAppService(ITournamentsRepository tournamentsRepository,
                                       ITournamentTeamRepository tournamentTeamRepository,
                                       ITournamentGameRepository tournamentGameRepository,
                                       IPlayerRepository playerRepository,
                                       IPlayerClubsRepository playerClubsRepository,
                                       IRankingQueueRepository rankingQueueRepository,
                                       IMapper mapper,
                                       IMediatorHandler mediatorHandler,
                                       IPlayerAppService playerAppService,
                                       TimeProvider timeProvider)
        {
            _tournamentsRepository = tournamentsRepository;
            _tournamentTeamRepository = tournamentTeamRepository;
            _tournamentGameRepository = tournamentGameRepository;
            _playerRepository = playerRepository;
            _playerClubsRepository = playerClubsRepository;
            _rankingQueueRepository = rankingQueueRepository;
            _mapper = mapper;
            _mediatorHandler = mediatorHandler;
            _playerAppService = playerAppService;
            _timeProvider = timeProvider;
        }

        public async Task<RequestResponse<IEnumerable<RankingPlayerViewModel>>> GetPlayers(Guid RankingId)
        {
            return new RequestResponse<IEnumerable<RankingPlayerViewModel>>(
                this._mapper.Map<IEnumerable<RankingPlayerViewModel>>(await _tournamentTeamRepository.GetAllByTournament(RankingId))
                , new Notifiable());
        }

        public async Task<RequestResponse<IEnumerable<RankingPlayerQueueViewModel>>> GetPlayersOnQueue(Guid RankingId)
        {
            return new RequestResponse<IEnumerable<RankingPlayerQueueViewModel>>(
                this._mapper.Map<IEnumerable<RankingPlayerQueueViewModel>>(await _rankingQueueRepository.GetByTournamentIdOrderByCreateDate(RankingId))
                , new Notifiable());
        }
        public async Task<RequestResponse<RankingPlayerViewModel>> AddPlayer(RankingPlayerViewModel model)
        {
            var noticable = new Notifiable();

            var ranking = _tournamentsRepository.GetById(model.TournamentUUId);
            var player = _playerRepository.GetById(model.PlayerUUId);

            await Task.WhenAll(ranking, player);
            var team = new TournamentTeam(await ranking, await player, true, model.UserId);

            team.Validate();
            noticable.AddNotifications(team.Notifications);
            if (team.Tournament?.IsFinish ?? false)
                noticable.AddNotification("O Ranking já foi finalizado");

            if (team.Tournament != null && team.Tournament.OnlyClubMembers)
            {
                var playersClub = await _playerClubsRepository.GetPlayerAndClubId(team.Tournament.ClubId, team.TeamId);
                if (playersClub is null)
                    noticable.AddNotification("Esse Ranking somente permite jogadores associados ao clube");
            }

            var playerInRanking = await _tournamentTeamRepository.GetAllByTournament(model.TournamentUUId);
            if (playerInRanking.Any(x => x.Player.UUId == model.PlayerUUId))
                noticable.AddNotification("Jogador já cadastro no Ranking");


            if (noticable.Valid)
            {
                using (var scope = new TransactionScope(TransactionScopeOption.Required, TransactionScopeAsyncFlowOption.Enabled))
                {
                    team = await _tournamentTeamRepository.InsertAsync(team);
                    scope.Complete();
                }
                QueueTaskEvent.Instance.AddTask(new PlayerInRankingEvent(team.UUId, team.Tournament.UUId, model.UserId, Domain.Enums.PlayerRankingActionEnum.Added, _timeProvider.GetUtcNow().UtcDateTime));
                return new RequestResponse<RankingPlayerViewModel>(_mapper.Map<RankingPlayerViewModel>(await _tournamentTeamRepository.GetById(team.Id)), noticable);
            }
            return new RequestResponse<RankingPlayerViewModel>(noticable);
        }

        public async Task<NoContentResponse> RemovePlayer(Guid Id, int UseId)
        {
            var noticable = new Notifiable();
            var orig = await _tournamentTeamRepository.GetById(Id);

            if (orig is null)
                throw new BusinessRuleException("Jogador não encontrado!");

            var playerIsPlaying = await _tournamentGameRepository.GetGameNotFinishByTeamAndTournamentId(orig.Tournament.UUId, orig.UUId);
            if (playerIsPlaying != null)
                noticable.AddNotification("Não pode remover um jogador em uma partida em andamento!");

            var playerInQueue = (await _rankingQueueRepository.GetByTournamentIdOrderByCreateDate(orig.Tournament.UUId))
                .FirstOrDefault(player => player.Team.UUId == orig.UUId);

            orig.Disable(UseId);
            if (noticable.Valid)
            {
                using (var scope = new TransactionScope(TransactionScopeOption.Required, TransactionScopeAsyncFlowOption.Enabled))
                {
                    if (playerInQueue != null)
                    {
                        playerInQueue.Disable(UseId);
                        await _rankingQueueRepository.DeleteAsync(playerInQueue);
                    }
                    await _tournamentTeamRepository.DeleteAsync(orig);
                    scope.Complete();
                }
                QueueTaskEvent.Instance.AddTask(new PlayerInRankingEvent(orig.UUId, orig.Tournament.UUId, UseId, Domain.Enums.PlayerRankingActionEnum.Deleted, _timeProvider.GetUtcNow().UtcDateTime));
            }
            return new NoContentResponse(noticable);
        }

        public async Task<RequestResponse<RankingPlayerViewModel>> AddPlayerQuickly(RankingAddPlayerQuicklyViewModel model)
        {
            var noticable = new Notifiable();
            var addPlayerModel = new RankingPlayerViewModel
            {
                IsActive = true,
                TournamentUUId = model.TournamentUUId,
                UserId = model.UserId,
            };

            var existPlayerByNumber = await _playerRepository.GetByPhoneNumber(model.PhoneNumber.OnlyNumbers());
            if (existPlayerByNumber != null)
            {
                addPlayerModel.PlayerUUId = existPlayerByNumber.UUId;
                return await AddPlayer(addPlayerModel);
            }

            var modelCreatePlayer = new PlayerCreateViewModel
            {
                ClubUUId = model.ClubUUId ?? Guid.Empty,
                Name = model.Name,
                Phone = model.PhoneNumber,
                UserId = model.UserId,
                Description = model.Description,
            };
            var resultPlayerCreate = await _playerAppService.CreatePlayer(modelCreatePlayer);
            noticable.AddNotifications(resultPlayerCreate.Notificacoes.Notifications);

            if (noticable.Invalid) return new RequestResponse<RankingPlayerViewModel>(noticable);

            addPlayerModel.PlayerUUId = resultPlayerCreate.Model.UUId;
            return await AddPlayer(addPlayerModel);
        }
    }
}
