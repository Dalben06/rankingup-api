using RankingUp.Application.Common.Messaging;
using RankingUp.Application.Common.Responses;
using RankingUp.Application.Common.ViewModels;
using RankingUp.Application.Matches.Mappings;
using RankingUp.Application.Matches.ViewModels;
using RankingUp.Application.Sessions.Mappings;
using RankingUp.Application.Sessions.ViewModels;
using RankingUp.Domain.Clubs;
using RankingUp.Domain.Common;
using RankingUp.Domain.Matches;
using RankingUp.Domain.Sessions;
using RankingUp.Domain.Sessions.Events;
using System.Transactions;

namespace RankingUp.Application.Sessions.Services
{
    public class RankingAppService : IRankingAppService
    {
        private readonly IRankingSessionRepository _sessionRepository;
        private readonly IMatchRepository _matchRepository;
        private readonly ISessionParticipantRepository _participantRepository;
        private readonly ISessionQueueEntryRepository _queueRepository;
        private readonly IClubRepository _clubRepository;
        private readonly IMediatorHandler _mediatorHandler;
        private readonly IEventQueue _eventQueue;
        private readonly TimeProvider _timeProvider;

        public RankingAppService(IRankingSessionRepository sessionRepository,
            IMatchRepository matchRepository,
            ISessionParticipantRepository participantRepository,
            ISessionQueueEntryRepository queueRepository,
            IClubRepository clubRepository,
            IMediatorHandler mediatorHandler,
            IEventQueue eventQueue,
            TimeProvider timeProvider)
        {
            _sessionRepository = sessionRepository;
            _matchRepository = matchRepository;
            _participantRepository = participantRepository;
            _queueRepository = queueRepository;
            _clubRepository = clubRepository;
            _mediatorHandler = mediatorHandler;
            _eventQueue = eventQueue;
            _timeProvider = timeProvider;
        }

        public async Task<RequestResponse<IEnumerable<RankingDetailViewModel>>> GetAllRankings()
        {
            return new RequestResponse<IEnumerable<RankingDetailViewModel>>(
                (await _sessionRepository.GetAll(true)).ToDetailViewModels()
                , new Notifiable());
        }

        public async Task<RequestResponse<PaginationViewModel<RankingDetailViewModel>>> GetRankingByFilter(TournamentFilter filter)
        {
            var result = (await _sessionRepository.GetTournamentsByFilter(filter)).ToViewModel();
            return new RequestResponse<PaginationViewModel<RankingDetailViewModel>>(
                result
                , new Notifiable());
        }


        public async Task<RequestResponse<RankingDetailViewModel>> GetRanking(Guid Id)
        {


            var result = (await _sessionRepository.GetById(Id))!;

            var gamesTask = _matchRepository.GetAllGamesByTournamentId(Id);
            var teamsTask = _participantRepository.GetAllByTournament(Id);

            await Task.WhenAll(gamesTask, teamsTask);

            result.Games = await gamesTask;
            result.Teams = await teamsTask;
            var responseDetail = result.ToDetailViewModel();
            if (result.IsRanking)
            {
                var rankingDomainService = new SessionStandingsService(result.Games.ToList(), result.Teams.ToList());
                responseDetail.Rankings = rankingDomainService.GetRankingTeams().ToViewModels();
            }

            return new RequestResponse<RankingDetailViewModel>(responseDetail, new Notifiable());
        }

        public async Task<RequestResponse<IEnumerable<RankingGameDetailViewModel>>> GetGames(Guid RankingId, bool IsFinished = false)
        {
            if (!IsFinished)
                return new RequestResponse<IEnumerable<RankingGameDetailViewModel>>(
               (await _matchRepository.GetGameNotFinishTournamentId(RankingId)).ToViewModels()
               , new Notifiable());


            return new RequestResponse<IEnumerable<RankingGameDetailViewModel>>(
                (await _matchRepository.GetAllGamesByTournamentId(RankingId)).ToViewModels()
                , new Notifiable());
        }


        public async Task<RequestResponse<IEnumerable<RankingDetailViewModel>>> GetRankingsByClub(Guid ClubId)
        {
            return new RequestResponse<IEnumerable<RankingDetailViewModel>>(
                (await _sessionRepository.GetAllByClub(ClubId)).ToDetailViewModels()
                , new Notifiable());
        }


        public async Task<RequestResponse<RankingDetailViewModel>> CreateRanking(RankingDetailViewModel model)
        {
            var noticable = new Notifiable();
            var rank = model.ToEntity();
            rank.SetClub(await _clubRepository.GetById(model.ClubUUId));

            if (model.SameInformationClub)
                rank.SetClubInfoInRank();

            rank.Validate();
            noticable.AddNotifications(rank.Notifications);
            if (noticable.Valid)
            {
                using (var scope = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled))
                {
                    rank = await _sessionRepository.InsertAsync(rank);
                    scope.Complete();
                }
                if (rank.IsStart)
                    _eventQueue.Enqueue(new RankingStartedEvent(rank.UUId, rank.CreatePersonId, _timeProvider.GetUtcNow().UtcDateTime));

                return new RequestResponse<RankingDetailViewModel>((await _sessionRepository.GetById(rank.Id))!.ToDetailViewModel(), noticable);
            }

            return new RequestResponse<RankingDetailViewModel>(noticable);
        }
        public async Task<NoContentResponse> StartRanking(Guid Id, int UseId)
        {
            var noticable = new Notifiable();
            var orig = await _sessionRepository.GetById(Id);

            if (orig is null)
                throw new BusinessRuleException("Ranking não encontrado!");

            if (orig.IsFinish)
                noticable.AddNotification("Ranking já foi finalizado!");

            if (!orig.IsActive)
                noticable.AddNotification("Ranking está inativo!");

            orig.StartEvent(UseId, _timeProvider.GetUtcNow().UtcDateTime);
            if (noticable.Valid)
            {
                using (var scope = new TransactionScope(TransactionScopeOption.Required, TransactionScopeAsyncFlowOption.Enabled))
                {
                    await _sessionRepository.UpdateAsync(orig);
                    scope.Complete();
                }
                _eventQueue.Enqueue(new RankingStartedEvent(orig.UUId, UseId, _timeProvider.GetUtcNow().UtcDateTime));
            }
            return new NoContentResponse(noticable);
        }
        public async Task<NoContentResponse> EndRanking(Guid Id, int UseId)
        {
            var noticable = new Notifiable();
            var orig = await _sessionRepository.GetById(Id);

            if (orig is null)
                throw new BusinessRuleException("Ranking não encontrado!");

            var playersInQueue = (await _queueRepository.GetByTournamentIdOrderByCreateDate(Id)).ToList();
            orig.FinishEvent(UseId, _timeProvider.GetUtcNow().UtcDateTime);
            if (noticable.Valid)
            {
                using (var scope = new TransactionScope(TransactionScopeOption.Required, TransactionScopeAsyncFlowOption.Enabled))
                {
                    await _sessionRepository.UpdateAsync(orig);
                    foreach (var playerQueue in playersInQueue)
                    {
                        playerQueue.Disable(UseId);
                        await _queueRepository.DeleteAsync(playerQueue);
                    }
                    scope.Complete();
                }
                _eventQueue.Enqueue(new RankingEndedEvent(orig.UUId, UseId, _timeProvider.GetUtcNow().UtcDateTime));
            }
            return new NoContentResponse(noticable);
        }

        public async Task<RequestResponse<RankingDetailViewModel>> UpdateRanking(RankingDetailViewModel model)
        {
            var noticable = new Notifiable();
            var orig = await _sessionRepository.GetById(model.UUId);

            if (orig is null)
                throw new BusinessRuleException("Ranking não encontrado!");

            model.ApplyTo(orig);
            var rank = orig;
            rank.SetClub(await _clubRepository.GetById(model.ClubUUId));
            if (model.SameInformationClub)
                rank.SetClubInfoInRank();

            rank.Validate();
            noticable.AddNotifications(rank.Notifications);
            if (noticable.Valid)
            {
                using (var scope = new TransactionScope(TransactionScopeOption.Required, TransactionScopeAsyncFlowOption.Enabled))
                {
                    await _sessionRepository.UpdateAsync(rank);
                    scope.Complete();
                }
                return new RequestResponse<RankingDetailViewModel>((await _sessionRepository.GetById(rank.UUId))!.ToDetailViewModel(), noticable);
            }
            return new RequestResponse<RankingDetailViewModel>(noticable);
        }


        public async Task<NoContentResponse> RemoveRanking(Guid Id, int UseId)
        {
            var noticable = new Notifiable();
            var orig = await _sessionRepository.GetById(Id);

            if (orig is null)
                throw new BusinessRuleException("Ranking não encontrado!");

            var GamePending = await _matchRepository.GetGameNotFinishTournamentId(orig.UUId);
            if (GamePending is not null && GamePending.Any())
                noticable.AddNotification("Não é possivel finalizar um ranking com partidas em andamento!");

            orig.Disable(UseId);
            if (noticable.Valid)
            {
                using (var scope = new TransactionScope(TransactionScopeOption.Required, TransactionScopeAsyncFlowOption.Enabled))
                {
                    await _sessionRepository.UpdateAsync(orig);
                    scope.Complete();
                }
            }
            return new NoContentResponse(noticable);
        }



    }
}
