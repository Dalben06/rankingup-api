using RankingUp.Application.Common.Messaging;
using RankingUp.Application.Common.Responses;
using RankingUp.Application.Players.Services;
using RankingUp.Application.Players.ViewModels;
using RankingUp.Application.Sessions.Mappings;
using RankingUp.Application.Sessions.ViewModels;
using RankingUp.Domain.Common;
using RankingUp.Domain.Common.Repositories;
using RankingUp.Domain.Common.Extensions;
using RankingUp.Domain.Matches;
using RankingUp.Domain.Players;
using RankingUp.Domain.Sessions;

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
        private readonly SessionQueueMatchmaker _matchmaker;
        private readonly IPlayerAppService _playerAppService;
        private readonly TimeProvider _timeProvider;
        private readonly IUnitOfWork _unitOfWork;

        public RankingPlayerAppService(IRankingSessionRepository sessionRepository,
                                       ISessionParticipantRepository participantRepository,
                                       IMatchRepository matchRepository,
                                       IPlayerRepository playerRepository,
                                       IPlayerClubRepository playerClubsRepository,
                                       ISessionQueueEntryRepository queueRepository,
                                       IMediatorHandler mediatorHandler,
                                       SessionQueueMatchmaker matchmaker,
                                       IPlayerAppService playerAppService,
                                       TimeProvider timeProvider,
                                       IUnitOfWork unitOfWork)
        {
            _sessionRepository = sessionRepository;
            _participantRepository = participantRepository;
            _matchRepository = matchRepository;
            _playerRepository = playerRepository;
            _playerClubsRepository = playerClubsRepository;
            _queueRepository = queueRepository;
            _mediatorHandler = mediatorHandler;
            _matchmaker = matchmaker;
            _playerAppService = playerAppService;
            _timeProvider = timeProvider;
            _unitOfWork = unitOfWork;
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

            var ranking = await _sessionRepository.GetById(model.SessionId);
            var player = await _playerRepository.GetById(model.PlayerId);
            var team = new SessionParticipant(ranking, player, true, model.UserId);

            team.Validate();
            noticable.AddNotifications(team.Notifications);
            if (team.Tournament?.IsFinish ?? false)
                noticable.AddNotification(SessionErrors.AlreadyFinished);

            if (team.Tournament is not null && team.Tournament.OnlyClubMembers)
            {
                var playersClub = await _playerClubsRepository.GetPlayerAndClubId(team.Tournament.ClubId, team.TeamId);
                if (playersClub is null)
                    noticable.AddNotification(SessionErrors.ClubMembersOnly);
            }

            var playerInRanking = await _participantRepository.GetAllByTournament(model.SessionId);
            if (playerInRanking.Any(x => x.Player!.UUId == model.PlayerId))
                noticable.AddNotification(SessionErrors.PlayerAlreadyJoined);


            if (noticable.Valid)
            {
                var session = team.Tournament!;
                await _unitOfWork.BeginTransactionAsync();
                team = await _participantRepository.InsertAsync(team);
                await _queueRepository.InsertAsync(new SessionQueueEntry(session, team, model.UserId));
                session.PlayerJoined(team, model.UserId, _timeProvider.GetUtcNow().UtcDateTime);
                var autoMatch = session.AutoQueue && session.IsStart && !session.IsFinish
                    ? (await _matchmaker.CreateMatchFromQueueAsync(session.UUId, model.UserId)).Match
                    : null;
                await _unitOfWork.CommitAsync();
                await _mediatorHandler.PublishDomainEvents(session);
                if (autoMatch is not null)
                    await _mediatorHandler.PublishDomainEvents(autoMatch);

                return new RequestResponse<RankingPlayerViewModel>((await _participantRepository.GetById(team.Id))!.ToViewModel(), noticable);
            }
            return new RequestResponse<RankingPlayerViewModel>(noticable);
        }

        public async Task<NoContentResponse> RemovePlayer(Guid sessionId, Guid participantId, int UseId)
        {
            var noticable = new Notifiable();
            var orig = await _participantRepository.GetById(participantId);

            if (orig is null || orig.Tournament?.UUId != sessionId)
                throw new BusinessRuleException(SessionErrors.ParticipantNotFound);

            var playerIsPlaying = await _matchRepository.GetGameNotFinishByTeamAndTournamentId(sessionId, orig.UUId);
            if (playerIsPlaying is not null)
                noticable.AddNotification(SessionErrors.PlayerInMatchInProgress);

            var playerInQueue = (await _queueRepository.GetByTournamentIdOrderByCreateDate(sessionId))
                .FirstOrDefault(player => player.Team!.UUId == orig.UUId);

            orig.Disable(UseId);
            if (noticable.Valid)
            {
                await _unitOfWork.BeginTransactionAsync();
                if (playerInQueue is not null)
                {
                    playerInQueue.Disable(UseId);
                    await _queueRepository.DeleteAsync(playerInQueue);
                }
                await _participantRepository.DeleteAsync(orig);
                orig.Tournament.PlayerLeft(orig, UseId, _timeProvider.GetUtcNow().UtcDateTime);
                await _unitOfWork.CommitAsync();
                await _mediatorHandler.PublishDomainEvents(orig.Tournament);
            }
            return new NoContentResponse(noticable);
        }

        public async Task<RequestResponse<RankingPlayerViewModel>> AddPlayerQuickly(RankingAddPlayerQuicklyViewModel model)
        {
            var noticable = new Notifiable();
            var addPlayerModel = new RankingPlayerViewModel
            {
                IsActive = true,
                SessionId = model.SessionId,
                UserId = model.UserId,
            };

            var existPlayerByNumber = await _playerRepository.GetByPhoneNumber(model.PhoneNumber.OnlyNumbers()!);
            if (existPlayerByNumber is not null)
            {
                addPlayerModel.PlayerId = existPlayerByNumber.UUId;
                return await AddPlayer(addPlayerModel);
            }

            var modelCreatePlayer = new PlayerCreateViewModel
            {
                ClubId = model.ClubId ?? Guid.Empty,
                Name = model.Name!,
                Phone = model.PhoneNumber!,
                UserId = model.UserId,
                Description = model.Description,
            };
            var resultPlayerCreate = await _playerAppService.CreatePlayer(modelCreatePlayer);
            noticable.AddNotifications(resultPlayerCreate.Notifications.Notifications);

            if (noticable.Invalid) return new RequestResponse<RankingPlayerViewModel>(noticable);

            addPlayerModel.PlayerId = resultPlayerCreate.Model!.Id;
            return await AddPlayer(addPlayerModel);
        }
    }
}
