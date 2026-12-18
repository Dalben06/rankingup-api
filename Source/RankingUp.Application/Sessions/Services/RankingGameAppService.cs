using RankingUp.Application.Common.Messaging;
using RankingUp.Application.Common.Responses;
using RankingUp.Application.Matches.Mappings;
using RankingUp.Application.Matches.ViewModels;
using RankingUp.Application.Sessions.Mappings;
using RankingUp.Application.Sessions.ViewModels;
using RankingUp.Domain.Common;
using RankingUp.Domain.Common.Repositories;
using RankingUp.Domain.Matches;
using RankingUp.Domain.Sessions;

namespace RankingUp.Application.Sessions.Services
{
    public class RankingGameAppService : IRankingGameService
    {

        private readonly IRankingSessionRepository _sessionRepository;
        private readonly ISessionParticipantRepository _participantRepository;
        private readonly IMatchRepository _matchRepository;
        private readonly ISessionQueueEntryRepository _queueRepository;
        private readonly IMediatorHandler _mediatorHandler;
        private readonly TimeProvider _timeProvider;
        private readonly IUnitOfWork _unitOfWork;
        private readonly SessionQueueMatchmaker _matchmaker;

        public RankingGameAppService(IRankingSessionRepository sessionRepository,
                                     ISessionParticipantRepository participantRepository,
                                     IMatchRepository matchRepository,
                                     ISessionQueueEntryRepository queueRepository,
                                     IMediatorHandler mediatorHandler,
                                     TimeProvider timeProvider,
                                     IUnitOfWork unitOfWork,
                                     SessionQueueMatchmaker matchmaker)
        {
            _sessionRepository = sessionRepository;
            _participantRepository = participantRepository;
            _matchRepository = matchRepository;
            _queueRepository = queueRepository;
            _mediatorHandler = mediatorHandler;
            _timeProvider = timeProvider;
            _unitOfWork = unitOfWork;
            _matchmaker = matchmaker;
        }

        public async Task<RequestResponse<IEnumerable<RankingGameDetailViewModel>>> GetGames(Guid RankingId, bool? IsFinished)
        {
            if (IsFinished.HasValue && !IsFinished.GetValueOrDefault())
                return new RequestResponse<IEnumerable<RankingGameDetailViewModel>>(
               (await _matchRepository.GetGameNotFinishTournamentId(RankingId)).ToViewModels()
               , new Notifiable());


            return new RequestResponse<IEnumerable<RankingGameDetailViewModel>>(
                (await _matchRepository.GetAllGamesByTournamentId(RankingId)).ToViewModels()
                , new Notifiable());
        }

        public async Task<RequestResponse<IEnumerable<RankingTeamViewModel>>> GetRankingPlayers(Guid RankingId)
        {
            var games = await _matchRepository.GetAllGamesByTournamentId(RankingId);
            var teams = await _participantRepository.GetAllByTournament(RankingId);
            var domainService = new SessionStandingsService(games.ToList(), teams.ToList());


            return new RequestResponse<IEnumerable<RankingTeamViewModel>>(
                domainService.GetRankingTeams().ToViewModels()
                , new Notifiable());
        }

        public async Task<RequestResponse<RankingGameDetailViewModel>> CreateGame(RankingCreateGameViewModel model)
        {
            var noticable = new Notifiable();
            var teamOne = await _participantRepository.GetById(model.TeamOneId);
            var teamTwo = await _participantRepository.GetById(model.TeamTwoId);
            var ranking = await _sessionRepository.GetById(model.SessionId);

            var game = new Match(
                teamOne,
                teamTwo,
                ranking, model.UserId);

            game.Validate();

            noticable.AddNotifications(game.Notifications);

            if (game.Tournament?.IsFinish ?? false)
                noticable.AddNotification(SessionErrors.AlreadyFinished);

            if (teamOne is not null && teamTwo is not null && teamOne.Id == teamTwo.Id)
                noticable.AddNotification(MatchErrors.SameTeamOnBothSides);

            if (ranking is not null && (teamOne?.TournamentId != ranking.Id || teamTwo?.TournamentId != ranking.Id))
                noticable.AddNotification(MatchErrors.TeamNotInSession);

            if (game.Tournament is not null)
            {
                var gamePlaying = await _matchRepository.GetGameNotFinishTournamentId(game.Tournament.UUId);
                if (gamePlaying is not null && gamePlaying.Count() >= game.Tournament.MatchSameTime)
                    noticable.AddNotification(SessionErrors.SimultaneousMatchesLimitReached);
            }

            if (noticable.Valid)
            {
                var playersInQueue = await _queueRepository.GetByTournamentIdOrderByCreateDate(model.SessionId);
                var playersToDeleteInQueue = playersInQueue
                    .Where(player => player.TeamId == teamOne!.Id || player.TeamId == teamTwo!.Id)
                    .ToList();

                await _unitOfWork.BeginTransactionAsync();
                foreach (var playerQueue in playersToDeleteInQueue)
                {
                    playerQueue.Disable(model.UserId);
                    await _queueRepository.DeleteAsync(playerQueue);
                }
                game = await _matchRepository.InsertAsync(game);
                game.RecordCreated(_timeProvider.GetUtcNow().UtcDateTime);
                await _unitOfWork.CommitAsync();
                await _mediatorHandler.PublishDomainEvents(game);
                return new RequestResponse<RankingGameDetailViewModel>((await _matchRepository.GetById(game.Id))!.ToViewModel(), noticable);
            }
            return new RequestResponse<RankingGameDetailViewModel>(noticable);
        }

        public async Task<RequestResponse<RankingGameDetailViewModel>> CreateGameUsingQueue(Guid TournamentId, int UserId)
        {
            await _unitOfWork.BeginTransactionAsync();
            var queueMatch = await _matchmaker.CreateMatchFromQueueAsync(TournamentId, UserId);
            await _unitOfWork.CommitAsync();
            if (queueMatch.Match is null)
                return new RequestResponse<RankingGameDetailViewModel>(queueMatch.Notifications);

            await _mediatorHandler.PublishDomainEvents(queueMatch.Match);
            return new RequestResponse<RankingGameDetailViewModel>(
                (await _matchRepository.GetById(queueMatch.Match.Id))!.ToViewModel(), queueMatch.Notifications);
        }

        public async Task<RequestResponse<RankingGameDetailViewModel>> UpdateGame(RankingGameDetailViewModel model)
        {
            var noticable = new Notifiable();
            var orig = await _matchRepository.GetById(model.Id);
            if (orig is null)
                throw new BusinessRuleException(MatchErrors.NotFound);

            var game = new Match(model.TeamOneGamePoints, model.TeamTwoGamePoints,
                orig.TeamOne,
                orig.TeamTwo,
                (await _sessionRepository.GetById(orig.TournamentId)),
                model.UserId, model.IsFinished);

            game.Validate();
            noticable.AddNotifications(game.Notifications);

            if (game.Tournament?.IsFinish ?? false)
                noticable.AddNotification(SessionErrors.AlreadyFinished);

            if (noticable.Valid)
            {
                game.Id = orig.Id;
                game.UUId = orig.UUId;
                var session = game.Tournament!;
                var playersBackToQueue = !orig.IsFinished && game.IsFinished && session.IsStart && !session.IsFinish;

                await _unitOfWork.BeginTransactionAsync();
                await _matchRepository.UpdateAsync(game);
                if (playersBackToQueue)
                {
                    await _queueRepository.InsertAsync(new SessionQueueEntry(session, game.TeamOne, model.UserId));
                    await _queueRepository.InsertAsync(new SessionQueueEntry(session, game.TeamTwo, model.UserId));
                }
                game.RecordUpdated(orig.IsFinished, _timeProvider.GetUtcNow().UtcDateTime);
                var autoMatch = playersBackToQueue && session.AutoQueue
                    ? (await _matchmaker.CreateMatchFromQueueAsync(session.UUId, model.UserId)).Match
                    : null;
                await _unitOfWork.CommitAsync();
                await _mediatorHandler.PublishDomainEvents(game);
                if (autoMatch is not null)
                    await _mediatorHandler.PublishDomainEvents(autoMatch);

                return new RequestResponse<RankingGameDetailViewModel>((await _matchRepository.GetById(game.Id))!.ToViewModel(), noticable);
            }
            return new RequestResponse<RankingGameDetailViewModel>(noticable);
        }


    }
}
