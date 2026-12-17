using RankingUp.Application.Common.Messaging;
using RankingUp.Application.Common.Responses;
using RankingUp.Application.Players.Services;
using RankingUp.Application.Players.ViewModels;
using RankingUp.Application.Sessions.Mappings;
using RankingUp.Application.Sessions.ViewModels;
using RankingUp.Domain.Common;
using RankingUp.Domain.Common.Extensions;
using RankingUp.Domain.Matches;
using RankingUp.Domain.Players;
using RankingUp.Domain.Sessions;
using RankingUp.Domain.Sessions.Events;
using System.Transactions;

namespace RankingUp.Application.Sessions.Services
{
    public class RankingPlayerAppService : IRankingPlayerService
    {
        private readonly IRankingSessionRepository _sessionRepository;
        private readonly ISessionParticipantRepository _participantRepository;
        private readonly IMatchRepository _matchRepository;
        private readonly IPlayerRepository _playerRepository;
        private readonly IPlayerClubRepository _playerClubsRepository;
        private readonly ISessionQueueEntryRepository _queueRepository;
        private readonly IMediatorHandler _mediatorHandler;
        private readonly IEventQueue _eventQueue;
        private readonly IPlayerAppService _playerAppService;
        private readonly TimeProvider _timeProvider;

        public RankingPlayerAppService(IRankingSessionRepository sessionRepository,
                                       ISessionParticipantRepository participantRepository,
                                       IMatchRepository matchRepository,
                                       IPlayerRepository playerRepository,
                                       IPlayerClubRepository playerClubsRepository,
                                       ISessionQueueEntryRepository queueRepository,
                                       IMediatorHandler mediatorHandler,
                                       IEventQueue eventQueue,
                                       IPlayerAppService playerAppService,
                                       TimeProvider timeProvider)
        {
            _sessionRepository = sessionRepository;
            _participantRepository = participantRepository;
            _matchRepository = matchRepository;
            _playerRepository = playerRepository;
            _playerClubsRepository = playerClubsRepository;
            _queueRepository = queueRepository;
            _mediatorHandler = mediatorHandler;
            _eventQueue = eventQueue;
            _playerAppService = playerAppService;
            _timeProvider = timeProvider;
        }

        public async Task<RequestResponse<IEnumerable<RankingPlayerViewModel>>> GetPlayers(Guid RankingId)
        {
            return new RequestResponse<IEnumerable<RankingPlayerViewModel>>(
                (await _participantRepository.GetAllByTournament(RankingId)).ToViewModels()
                , new Notifiable());
        }

        public async Task<RequestResponse<IEnumerable<RankingPlayerQueueViewModel>>> GetPlayersOnQueue(Guid RankingId)
        {
            return new RequestResponse<IEnumerable<RankingPlayerQueueViewModel>>(
                (await _queueRepository.GetByTournamentIdOrderByCreateDate(RankingId)).ToViewModels()
                , new Notifiable());
        }
        public async Task<RequestResponse<RankingPlayerViewModel>> AddPlayer(RankingPlayerViewModel model)
        {
            var noticable = new Notifiable();

            var ranking = _sessionRepository.GetById(model.TournamentUUId);
            var player = _playerRepository.GetById(model.PlayerUUId);

            await Task.WhenAll(ranking, player);
            var team = new SessionParticipant(await ranking, await player, true, model.UserId);

            team.Validate();
            noticable.AddNotifications(team.Notifications);
            if (team.Tournament?.IsFinish ?? false)
                noticable.AddNotification("O Ranking já foi finalizado");

            if (team.Tournament is not null && team.Tournament.OnlyClubMembers)
            {
                var playersClub = await _playerClubsRepository.GetPlayerAndClubId(team.Tournament.ClubId, team.TeamId);
                if (playersClub is null)
                    noticable.AddNotification("Esse Ranking somente permite jogadores associados ao clube");
            }

            var playerInRanking = await _participantRepository.GetAllByTournament(model.TournamentUUId);
            if (playerInRanking.Any(x => x.Player!.UUId == model.PlayerUUId))
                noticable.AddNotification("Jogador já cadastro no Ranking");


            if (noticable.Valid)
            {
                using (var scope = new TransactionScope(TransactionScopeOption.Required, TransactionScopeAsyncFlowOption.Enabled))
                {
                    team = await _participantRepository.InsertAsync(team);
                    scope.Complete();
                }
                _eventQueue.Enqueue(new PlayerInRankingEvent(team.UUId, team.Tournament!.UUId, model.UserId, PlayerRankingActionEnum.Added, _timeProvider.GetUtcNow().UtcDateTime));
                return new RequestResponse<RankingPlayerViewModel>((await _participantRepository.GetById(team.Id))!.ToViewModel(), noticable);
            }
            return new RequestResponse<RankingPlayerViewModel>(noticable);
        }

        public async Task<NoContentResponse> RemovePlayer(Guid Id, int UseId)
        {
            var noticable = new Notifiable();
            var orig = await _participantRepository.GetById(Id);

            if (orig is null)
                throw new BusinessRuleException("Jogador não encontrado!");

            var playerIsPlaying = await _matchRepository.GetGameNotFinishByTeamAndTournamentId(orig.Tournament!.UUId, orig.UUId);
            if (playerIsPlaying is not null)
                noticable.AddNotification("Não pode remover um jogador em uma partida em andamento!");

            var playerInQueue = (await _queueRepository.GetByTournamentIdOrderByCreateDate(orig.Tournament.UUId))
                .FirstOrDefault(player => player.Team!.UUId == orig.UUId);

            orig.Disable(UseId);
            if (noticable.Valid)
            {
                using (var scope = new TransactionScope(TransactionScopeOption.Required, TransactionScopeAsyncFlowOption.Enabled))
                {
                    if (playerInQueue is not null)
                    {
                        playerInQueue.Disable(UseId);
                        await _queueRepository.DeleteAsync(playerInQueue);
                    }
                    await _participantRepository.DeleteAsync(orig);
                    scope.Complete();
                }
                _eventQueue.Enqueue(new PlayerInRankingEvent(orig.UUId, orig.Tournament.UUId, UseId, PlayerRankingActionEnum.Deleted, _timeProvider.GetUtcNow().UtcDateTime));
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

            var existPlayerByNumber = await _playerRepository.GetByPhoneNumber(model.PhoneNumber.OnlyNumbers()!);
            if (existPlayerByNumber is not null)
            {
                addPlayerModel.PlayerUUId = existPlayerByNumber.UUId;
                return await AddPlayer(addPlayerModel);
            }

            var modelCreatePlayer = new PlayerCreateViewModel
            {
                ClubUUId = model.ClubUUId ?? Guid.Empty,
                Name = model.Name!,
                Phone = model.PhoneNumber!,
                UserId = model.UserId,
                Description = model.Description,
            };
            var resultPlayerCreate = await _playerAppService.CreatePlayer(modelCreatePlayer);
            noticable.AddNotifications(resultPlayerCreate.Notificacoes.Notifications);

            if (noticable.Invalid) return new RequestResponse<RankingPlayerViewModel>(noticable);

            addPlayerModel.PlayerUUId = resultPlayerCreate.Model!.UUId;
            return await AddPlayer(addPlayerModel);
        }
    }
}
