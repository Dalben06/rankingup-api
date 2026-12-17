using RankingUp.Application.Common.Messaging;
using RankingUp.Application.Common.Responses;
using RankingUp.Application.Matches.Mappings;
using RankingUp.Application.Matches.ViewModels;
using RankingUp.Application.Sessions.Mappings;
using RankingUp.Application.Sessions.ViewModels;
using RankingUp.Domain.Common;
using RankingUp.Domain.Matches;
using RankingUp.Domain.Sessions;
using RankingUp.Domain.Sessions.Events;
using System.Transactions;

namespace RankingUp.Application.Sessions.Services
{
    public class RankingGameAppService : IRankingGameService
    {

        private readonly IRankingSessionRepository _sessionRepository;
        private readonly ISessionParticipantRepository _participantRepository;
        private readonly IMatchRepository _matchRepository;
        private readonly ISessionQueueEntryRepository _queueRepository;
        private readonly IMediatorHandler _mediatorHandler;
        private readonly IEventQueue _eventQueue;
        private readonly TimeProvider _timeProvider;

        public RankingGameAppService(IRankingSessionRepository sessionRepository,
                                     ISessionParticipantRepository participantRepository,
                                     IMatchRepository matchRepository,
                                     ISessionQueueEntryRepository queueRepository,
                                     IMediatorHandler mediatorHandler,
                                     IEventQueue eventQueue,
                                     TimeProvider timeProvider)
        {
            _sessionRepository = sessionRepository;
            _participantRepository = participantRepository;
            _matchRepository = matchRepository;
            _queueRepository = queueRepository;
            _mediatorHandler = mediatorHandler;
            _eventQueue = eventQueue;
            _timeProvider = timeProvider;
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
            var games = _matchRepository.GetAllGamesByTournamentId(RankingId);
            var teams = _participantRepository.GetAllByTournament(RankingId);

            await Task.WhenAll(games, teams);
            var domainService = new SessionStandingsService((await games).ToList(), (await teams).ToList());


            return new RequestResponse<IEnumerable<RankingTeamViewModel>>(
                domainService.GetRankingTeams().ToViewModels()
                , new Notifiable());
        }

        public async Task<RequestResponse<RankingGameDetailViewModel>> CreateGame(RankingCreateGameViewModel model)
        {
            var noticable = new Notifiable();
            var teamOneTask = _participantRepository.GetById(model.TeamOneUUId);
            var teamTwoTask = _participantRepository.GetById(model.TeamTwoUUId);
            var rankingTask = _sessionRepository.GetById(model.TournamentUUId);

            await Task.WhenAll(teamOneTask, teamTwoTask, rankingTask);

            var teamOne = await teamOneTask;
            var teamTwo = await teamTwoTask;
            var ranking = await rankingTask;

            var game = new Match(
                teamOne,
                teamTwo,
                ranking, model.UserId);

            game.Validate();

            noticable.AddNotifications(game.Notifications);

            if (game.Tournament?.IsFinish ?? false)
                noticable.AddNotification("O Ranking já foi finalizado");

            if (teamOne is not null && teamTwo is not null && teamOne.Id == teamTwo.Id)
                noticable.AddNotification("Os times da partida devem ser diferentes");

            if (ranking is not null && (teamOne?.TournamentId != ranking.Id || teamTwo?.TournamentId != ranking.Id))
                noticable.AddNotification("Os times devem pertencer ao Ranking informado");

            if (game.Tournament is not null)
            {
                var gamePlaying = await _matchRepository.GetGameNotFinishTournamentId(game.Tournament.UUId);
                if (gamePlaying is not null && gamePlaying.Count() >= game.Tournament.MatchSameTime)
                    noticable.AddNotification("O numero maximo de jogos ao mesmo tempo foi atingido");
            }

            if (noticable.Valid)
            {
                var playersInQueue = await _queueRepository.GetByTournamentIdOrderByCreateDate(model.TournamentUUId);
                var playersToDeleteInQueue = playersInQueue
                    .Where(player => player.TeamId == teamOne!.Id || player.TeamId == teamTwo!.Id)
                    .ToList();

                using (var scope = new TransactionScope(TransactionScopeOption.Required, TransactionScopeAsyncFlowOption.Enabled))
                {
                    foreach (var playerQueue in playersToDeleteInQueue)
                    {
                        playerQueue.Disable(model.UserId);
                        await _queueRepository.DeleteAsync(playerQueue);
                    }
                    game = await _matchRepository.InsertAsync(game);
                    scope.Complete();
                }
                _eventQueue.Enqueue(new RankingGameCreatedEvent(game.UUId, game.Tournament!.UUId, game.TeamOne!.UUId, game.TeamTwo!.UUId, game.CreatePersonId, _timeProvider.GetUtcNow().UtcDateTime));
                return new RequestResponse<RankingGameDetailViewModel>((await _matchRepository.GetById(game.Id))!.ToViewModel(), noticable);
            }
            return new RequestResponse<RankingGameDetailViewModel>(noticable);
        }

        public async Task<RequestResponse<RankingGameDetailViewModel>> CreateGameUsingQueue(Guid TournamentId, int UserId)
        {
            var noticable = new Notifiable();
            var playersInQueueTask = _queueRepository.GetByTournamentIdOrderByCreateDate(TournamentId);
            var gamesTask = _matchRepository.GetAllGamesByTournamentId(TournamentId);
            var gamesPlayingTask = _matchRepository.GetGameNotFinishTournamentId(TournamentId);
            var rankingTask = _sessionRepository.GetById(TournamentId);

            await Task.WhenAll(playersInQueueTask, gamesTask, gamesPlayingTask, rankingTask);

            var playersInQueue = (await playersInQueueTask).ToList();
            if (playersInQueue.Count <= 1)
            {
                noticable.AddNotification("Não há jogadores suficientes na Fila");
                return new RequestResponse<RankingGameDetailViewModel>(noticable);
            }

            var games = await gamesTask;
            var gamesPlaying = await gamesPlayingTask;
            var ranking = await rankingTask;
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
                ranking, UserId);

            game.Validate();
            noticable.AddNotifications(game.Notifications);

            if (game.Tournament?.IsFinish ?? false)
                noticable.AddNotification("O Ranking já foi finalizado");

            if (team2 is null || team1.Id == team2.Id)
                noticable.AddNotification("Não há times diferentes suficientes na Fila");

            if (ranking is not null && (team1.TournamentId != ranking.Id || team2?.TournamentId != ranking.Id))
                noticable.AddNotification("Os times devem pertencer ao Ranking informado");

            if (game.Tournament is not null)
            {
                if (gamesPlaying is not null && gamesPlaying.Count() >= game.Tournament.MatchSameTime)
                    noticable.AddNotification("O numero maximo de jogos ao mesmo tempo foi atingido");
            }

            if (noticable.Valid)
            {
                var playerToDeleteInQueue = playersInQueue
                    .Where(player => player.TeamId == team1.Id || player.TeamId == team2!.Id)
                    .ToList();
                using (var scope = new TransactionScope(TransactionScopeOption.Required, TransactionScopeAsyncFlowOption.Enabled))
                {
                    foreach (var playerQueue in playerToDeleteInQueue)
                    {
                        playerQueue.Disable(UserId);
                        await _queueRepository.DeleteAsync(playerQueue);
                    }
                    game = await _matchRepository.InsertAsync(game);
                    scope.Complete();
                }
                _eventQueue.Enqueue(new RankingGameCreatedEvent(game.UUId, game.Tournament!.UUId, game.TeamOne!.UUId, game.TeamTwo!.UUId, game.CreatePersonId, _timeProvider.GetUtcNow().UtcDateTime));
                return new RequestResponse<RankingGameDetailViewModel>((await _matchRepository.GetById(game.Id))!.ToViewModel(), noticable);
            }
            return new RequestResponse<RankingGameDetailViewModel>(noticable);
        }



        public async Task<RequestResponse<RankingGameDetailViewModel>> UpdateGame(RankingGameDetailViewModel model)
        {
            var noticable = new Notifiable();
            var orig = await _matchRepository.GetById(model.UUId);
            if (orig is null)
                throw new BusinessRuleException("Jogo não encontrado!");

            var game = new Match(model.TeamOneGamePoints, model.TeamTwoGamePoints,
                orig.TeamOne,
                orig.TeamTwo,
                (await _sessionRepository.GetById(orig.TournamentId)),
                model.UserId, model.IsFinished);

            game.Validate();
            noticable.AddNotifications(game.Notifications);

            if (game.Tournament?.IsFinish ?? false)
                noticable.AddNotification("O Ranking já foi finalizado");

            if (noticable.Valid)
            {
                game.Id = orig.Id;
                game.UUId = orig.UUId;
                using (var scope = new TransactionScope(TransactionScopeOption.Required, TransactionScopeAsyncFlowOption.Enabled))
                {
                    await _matchRepository.UpdateAsync(game);
                    scope.Complete();
                }

                _eventQueue.Enqueue(new RankingGameUpdatedEvent(game.UUId, game.Tournament!.UUId,
                        game.IsFinished, game.TeamOne!.UUId, game.TeamTwo!.UUId, game.UpdatePersonId, !orig.IsFinished && game.IsFinished, _timeProvider.GetUtcNow().UtcDateTime));

                return new RequestResponse<RankingGameDetailViewModel>((await _matchRepository.GetById(game.Id))!.ToViewModel(), noticable);
            }
            return new RequestResponse<RankingGameDetailViewModel>(noticable);
        }


    }
}
