using MediatR;
using RankingUp.Application.Matches.Mappings;
using RankingUp.Application.Sessions.Mappings;
using RankingUp.Application.Sessions.Services;
using RankingUp.Application.Sessions.ViewModels;
using RankingUp.Domain.Matches;
using RankingUp.Domain.Sessions;
using RankingUp.Domain.Sessions.Events;
using System.Transactions;

namespace RankingUp.Application.Sessions.Events
{
    public sealed class RankingEventHandler : INotificationHandler<PlayerInRankingEvent>,
                                       INotificationHandler<RankingStartedEvent>,
                                       INotificationHandler<RankingEndedEvent>,
                                       INotificationHandler<RankingGameCreatedEvent>,
                                       INotificationHandler<RankingGameUpdatedEvent>
    {

        private readonly IRankingSessionRepository _sessionRepository;
        private readonly ISessionParticipantRepository _participantRepository;
        private readonly IMatchRepository _matchRepository;
        private readonly ISessionQueueEntryRepository _queueRepository;
        private readonly IRankingGameService _rankingGameService;
        private readonly ISessionLiveUpdates _liveUpdates;
        private readonly TimeProvider _timeProvider;

        public RankingEventHandler(IRankingSessionRepository sessionRepository,
                                   ISessionParticipantRepository participantRepository,
                                   IMatchRepository matchRepository,
                                   ISessionQueueEntryRepository queueRepository,
                                   ISessionLiveUpdates liveUpdates,
                                   IRankingGameService rankingGameService,
                                   TimeProvider timeProvider)
        {
            _sessionRepository = sessionRepository;
            _participantRepository = participantRepository;
            _matchRepository = matchRepository;
            _queueRepository = queueRepository;
            _liveUpdates = liveUpdates;
            _rankingGameService = rankingGameService;
            _timeProvider = timeProvider;
        }

        public async Task Handle(PlayerInRankingEvent notification, CancellationToken cancellationToken)
        {
            var tournament = (await _sessionRepository.GetById(notification.TournamentUUId))!;

            if (notification.Action == PlayerRankingActionEnum.Added)
            {
                var team = await _participantRepository.GetById(notification.UUId);
                using (var scope = new TransactionScope(TransactionScopeOption.Required, TransactionScopeAsyncFlowOption.Enabled))
                {
                    await _queueRepository.InsertAsync(new SessionQueueEntry(tournament, team, notification.UserId));
                    scope.Complete();
                }
            }
            else
            {
                var playerInQueue = (await _queueRepository.GetByTournamentIdOrderByCreateDate(notification.TournamentUUId))
                    ?.FirstOrDefault(x => x.Team!.UUId == notification.UUId);

                if (playerInQueue is not null)
                {
                    using (var scope = new TransactionScope(TransactionScopeOption.Required, TransactionScopeAsyncFlowOption.Enabled))
                    {
                        playerInQueue.Disable(notification.UserId);
                        await _queueRepository.DeleteAsync(playerInQueue);
                        scope.Complete();
                    }
                }

            }

            var signalrEvent = new RankingUpdateSignalr(
                notification.UUId,
                notification.Action == PlayerRankingActionEnum.Added ? SignalrRankingEventType.PlayerAdded : SignalrRankingEventType.PlayerRemoved,
                notification.Action == PlayerRankingActionEnum.Added
                ? (await _participantRepository.GetById(notification.UUId))!.ToViewModel()
                : new RankingPlayerViewModel { UUId = notification.UUId, TournamentUUId = notification.TournamentUUId }, _timeProvider.GetUtcNow().UtcDateTime);


            await _liveUpdates.SendAsync(notification.TournamentUUId, signalrEvent);

            if (tournament.AutoQueue && notification.Action == PlayerRankingActionEnum.Added && tournament.IsStart && !tournament.IsFinish)
                await _rankingGameService.CreateGameUsingQueue(notification.TournamentUUId, notification.UserId);
        }

        public async Task Handle(RankingStartedEvent notification, CancellationToken cancellationToken)
        {
            var tournament = (await _sessionRepository.GetById(notification.UUId))!;
            var signalrEvent = new RankingUpdateSignalr(
               notification.UUId,
               SignalrRankingEventType.RankingStarted,
               tournament.ToDetailViewModel(), _timeProvider.GetUtcNow().UtcDateTime);
            await _liveUpdates.SendAsync(notification.UUId, signalrEvent);

            if (tournament.AutoQueue)
            {
                var playersInQueue = await this._queueRepository.GetByTournamentIdOrderByCreateDate(notification.UUId);
                if (playersInQueue.Any())
                {
                    for (int i = 0; i < playersInQueue.Count(); i += 2)
                        await _rankingGameService.CreateGameUsingQueue(notification.UUId, notification.UserId);
                }
            }

        }

        public async Task Handle(RankingEndedEvent notification, CancellationToken cancellationToken)
        {
            var tournament = (await _sessionRepository.GetById(notification.UUId))!;
            var signalrEvent = new RankingUpdateSignalr(
               notification.UUId,
               SignalrRankingEventType.RankingFinished,
               tournament.ToDetailViewModel(), _timeProvider.GetUtcNow().UtcDateTime);
            await _liveUpdates.SendAsync(notification.UUId, signalrEvent);


        }

        public async Task Handle(RankingGameCreatedEvent notification, CancellationToken cancellationToken)
        {

            var signalrEvent = new RankingUpdateSignalr(
               notification.UUId,
               SignalrRankingEventType.GameCreated,
               (await _matchRepository.GetById(notification.UUId))!.ToViewModel(), _timeProvider.GetUtcNow().UtcDateTime);

            await _liveUpdates.SendAsync(notification.TournamentId, signalrEvent);

        }

        public async Task Handle(RankingGameUpdatedEvent notification, CancellationToken cancellationToken)
        {
            var tournament = (await _sessionRepository.GetById(notification.TournamentId))!;
            var game = (await _matchRepository.GetById(notification.UUId))!;
            var signalrEvent = new RankingUpdateSignalr(
               notification.UUId,
               notification.IsFinished ? SignalrRankingEventType.GameFinished : SignalrRankingEventType.GameUpdated,
               game.ToViewModel(), _timeProvider.GetUtcNow().UtcDateTime);

            await _liveUpdates.SendAsync(notification.TournamentId, signalrEvent);

            if (notification.IsFinished && notification.NeedCreateMatch && tournament.IsStart && !tournament.IsFinish)
            {
                using (var scope = new TransactionScope(TransactionScopeOption.Required, TransactionScopeAsyncFlowOption.Enabled))
                {
                    await _queueRepository.InsertAsync(new SessionQueueEntry(tournament, game.TeamOne, notification.UserId));
                    await _queueRepository.InsertAsync(new SessionQueueEntry(tournament, game.TeamTwo, notification.UserId));
                    scope.Complete();
                }

                if (tournament.AutoQueue)
                {
                    var newTableRanking = await _rankingGameService.GetRankingPlayers(notification.TournamentId);
                    if (newTableRanking.Model!.Any())
                    {
                        var signalrEventRankingPlayers = new RankingUpdateSignalr(
                           notification.UUId,
                           SignalrRankingEventType.RankingTable,
                           newTableRanking.Model, _timeProvider.GetUtcNow().UtcDateTime);
                        await _liveUpdates.SendAsync(notification.TournamentId, signalrEventRankingPlayers);
                    }

                    await _rankingGameService.CreateGameUsingQueue(notification.TournamentId, notification.UserId);
                }
            }


        }

    }
}
