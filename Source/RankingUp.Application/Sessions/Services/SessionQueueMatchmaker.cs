using RankingUp.Domain.Common;
using RankingUp.Domain.Matches;
using RankingUp.Domain.Sessions;

namespace RankingUp.Application.Sessions.Services
{
    /// <summary>The match created from the queue, or the notifications that prevented it.</summary>
    public sealed record QueueMatch(Match? Match, Notifiable Notifications);

    /// <summary>
    /// Pairs the first player of a session's queue with the queued player they have faced least, removes both from the
    /// queue and inserts the match.
    /// </summary>
    /// <remarks>
    /// Only writes: the caller opens the transaction before, commits after, and then publishes the match's domain
    /// events. This lets a use case create the match inside its own unit of work (plan step 3.5).
    /// </remarks>
    public sealed class SessionQueueMatchmaker
    {
        private readonly IRankingSessionRepository _sessionRepository;
        private readonly IMatchRepository _matchRepository;
        private readonly ISessionQueueEntryRepository _queueRepository;
        private readonly TimeProvider _timeProvider;

        public SessionQueueMatchmaker(IRankingSessionRepository sessionRepository,
                                      IMatchRepository matchRepository,
                                      ISessionQueueEntryRepository queueRepository,
                                      TimeProvider timeProvider)
        {
            _sessionRepository = sessionRepository;
            _matchRepository = matchRepository;
            _queueRepository = queueRepository;
            _timeProvider = timeProvider;
        }

        public async Task<QueueMatch> CreateMatchFromQueueAsync(Guid sessionId, int userId)
        {
            var noticable = new Notifiable();
            var playersInQueue = (await _queueRepository.GetByTournamentIdOrderByCreateDate(sessionId)).ToList();
            if (playersInQueue.Count <= 1)
            {
                noticable.AddNotification(SessionErrors.NotEnoughPlayersInQueue);
                return new QueueMatch(null, noticable);
            }

            var games = await _matchRepository.GetAllGamesByTournamentId(sessionId);
            var gamesPlaying = await _matchRepository.GetGameNotFinishTournamentId(sessionId);
            var ranking = await _sessionRepository.GetById(sessionId);
            var team1 = playersInQueue.First().Team!;

            SessionParticipant? team2 = null;
            int gamesPlayedWithTeam1 = int.MaxValue;
            foreach (var rankingQueue in playersInQueue.Where(x => x.TeamId != team1.Id))
            {
                var gamesWithTeam1 = games.Count(x =>
                    (x.TeamOneId == team1.Id && x.TeamTwoId == rankingQueue.TeamId) ||
                    (x.TeamTwoId == team1.Id && x.TeamOneId == rankingQueue.TeamId));

                if (gamesWithTeam1 < gamesPlayedWithTeam1)
                {
                    gamesPlayedWithTeam1 = gamesWithTeam1;
                    team2 = rankingQueue.Team;
                }
            }

            var game = new Match(
                team1,
                team2,
                ranking, userId);

            game.Validate();
            noticable.AddNotifications(game.Notifications);

            if (game.Tournament?.IsFinish ?? false)
                noticable.AddNotification(SessionErrors.AlreadyFinished);

            if (team2 is null || team1.Id == team2.Id)
                noticable.AddNotification(SessionErrors.NotEnoughDistinctPlayersInQueue);

            if (ranking is not null && (team1.TournamentId != ranking.Id || team2?.TournamentId != ranking.Id))
                noticable.AddNotification(MatchErrors.TeamNotInSession);

            if (game.Tournament is not null)
            {
                if (gamesPlaying is not null && gamesPlaying.Count() >= game.Tournament.MatchSameTime)
                    noticable.AddNotification(SessionErrors.SimultaneousMatchesLimitReached);
            }

            if (noticable.Invalid)
                return new QueueMatch(null, noticable);

            var playerToDeleteInQueue = playersInQueue
                .Where(player => player.TeamId == team1.Id || player.TeamId == team2!.Id)
                .ToList();
            foreach (var playerQueue in playerToDeleteInQueue)
            {
                playerQueue.Disable(userId);
                await _queueRepository.DeleteAsync(playerQueue);
            }
            game = await _matchRepository.InsertAsync(game);
            game.RecordCreated(_timeProvider.GetUtcNow().UtcDateTime);
            return new QueueMatch(game, noticable);
        }
    }
}
