using MediatR;
using RankingUp.Application.Matches.Mappings;
using RankingUp.Application.Sessions.Mappings;
using RankingUp.Application.Sessions.ViewModels;
using RankingUp.Domain.Matches;
using RankingUp.Domain.Sessions;
using RankingUp.Domain.Sessions.Events;

namespace RankingUp.Application.Sessions.Events
{
    /// <summary>
    /// Sends the live SignalR updates of a session after its change is committed. Side effects only: every state
    /// change happens in the use case that raised the event (tech plan decision 7).
    /// </summary>
    public sealed class SessionLiveUpdatesHandler : INotificationHandler<PlayerInRankingEvent>,
                                                    INotificationHandler<RankingStartedEvent>,
                                                    INotificationHandler<RankingEndedEvent>,
                                                    INotificationHandler<RankingGameCreatedEvent>,
                                                    INotificationHandler<RankingGameUpdatedEvent>
    {
        private readonly IRankingSessionRepository _sessionRepository;
        private readonly ISessionParticipantRepository _participantRepository;
        private readonly IMatchRepository _matchRepository;
        private readonly ISessionLiveUpdates _liveUpdates;
        private readonly TimeProvider _timeProvider;

        public SessionLiveUpdatesHandler(IRankingSessionRepository sessionRepository,
                                         ISessionParticipantRepository participantRepository,
                                         IMatchRepository matchRepository,
                                         ISessionLiveUpdates liveUpdates,
                                         TimeProvider timeProvider)
        {
            _sessionRepository = sessionRepository;
            _participantRepository = participantRepository;
            _matchRepository = matchRepository;
            _liveUpdates = liveUpdates;
            _timeProvider = timeProvider;
        }

        public async Task Handle(PlayerInRankingEvent notification, CancellationToken cancellationToken)
        {
            var added = notification.Action == PlayerRankingActionEnum.Added;
            object player = added
                ? (await _participantRepository.GetById(notification.UUId))!.ToViewModel()
                : new RankingPlayerViewModel { UUId = notification.UUId, TournamentUUId = notification.TournamentUUId };

            await SendAsync(notification.TournamentUUId, notification.UUId,
                added ? SignalrRankingEventType.PlayerAdded : SignalrRankingEventType.PlayerRemoved, player);
        }

        public async Task Handle(RankingStartedEvent notification, CancellationToken cancellationToken)
        {
            var session = (await _sessionRepository.GetById(notification.UUId))!;
            await SendAsync(notification.UUId, notification.UUId, SignalrRankingEventType.RankingStarted, session.ToDetailViewModel());
        }

        public async Task Handle(RankingEndedEvent notification, CancellationToken cancellationToken)
        {
            var session = (await _sessionRepository.GetById(notification.UUId))!;
            await SendAsync(notification.UUId, notification.UUId, SignalrRankingEventType.RankingFinished, session.ToDetailViewModel());
        }

        public async Task Handle(RankingGameCreatedEvent notification, CancellationToken cancellationToken)
        {
            var match = (await _matchRepository.GetById(notification.UUId))!;
            await SendAsync(notification.TournamentId, notification.UUId, SignalrRankingEventType.GameCreated, match.ToViewModel());
        }

        /// <remarks>
        /// When the update finished the match of a started automatic-queue session, the new standings follow, as the
        /// two players went back to the queue.
        /// </remarks>
        public async Task Handle(RankingGameUpdatedEvent notification, CancellationToken cancellationToken)
        {
            var match = (await _matchRepository.GetById(notification.UUId))!;
            await SendAsync(notification.TournamentId, notification.UUId,
                notification.IsFinished ? SignalrRankingEventType.GameFinished : SignalrRankingEventType.GameUpdated,
                match.ToViewModel());

            if (!notification.NeedCreateMatch)
                return;

            var session = (await _sessionRepository.GetById(notification.TournamentId))!;
            if (!session.AutoQueue || !session.IsStart || session.IsFinish)
                return;

            var matches = await _matchRepository.GetAllGamesByTournamentId(notification.TournamentId);
            var participants = await _participantRepository.GetAllByTournament(notification.TournamentId);
            var standings = new SessionStandingsService(matches.ToList(), participants.ToList()).GetRankingTeams().ToViewModels();
            if (standings.Any())
                await SendAsync(notification.TournamentId, notification.UUId, SignalrRankingEventType.RankingTable, standings);
        }

        private Task SendAsync(Guid sessionUUId, Guid subjectUUId, SignalrRankingEventType type, object data)
            => _liveUpdates.SendAsync(sessionUUId,
                new RankingUpdateSignalr(subjectUUId, type, data, _timeProvider.GetUtcNow().UtcDateTime));
    }
}
