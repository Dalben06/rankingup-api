using Dapper.Contrib.Extensions;
using RankingUp.Domain.Common;
using RankingUp.Domain.Sessions;
using RankingUp.Domain.Sessions.Events;

namespace RankingUp.Domain.Matches
{
    [Table("TournamentGames")]
    public sealed class Match : AggregateRoot
    {

        public Match() : base(0)
        {

        }

        // new Game
        public Match(SessionParticipant? teamOne, SessionParticipant? teamTwo, RankingSession? tour, int UserId) : base(UserId)
        {
            IsFinished = false;
            SetTeamOne(teamOne);
            SetTeamTwo(teamTwo);
            SetTournament(tour);
        }

        // new Update/Finish game
        public Match(int teamOneGamePoints, int teamTwoGamePoints
            , SessionParticipant? teamOne, SessionParticipant? teamTwo, RankingSession? tour, int UserId, bool isFinished) : base(UserId)
        {
            TeamOneGamePoints = teamOneGamePoints;
            TeamTwoGamePoints = teamTwoGamePoints;
            IsFinished = isFinished;
            SetTeamOne(teamOne);
            SetTeamTwo(teamTwo);
            SetTournament(tour);
        }

        public int TournamentId { get; private set; }
        public int TeamOneId { get; private set; }
        public int TeamTwoId { get; private set; }
        public int TeamOneGamePoints { get; private set; }
        public int TeamTwoGamePoints { get; private set; }
        public bool IsFinished { get; private set; }
        [Computed]
        public SessionParticipant? TeamOne { get; private set; }
        [Computed]
        public SessionParticipant? TeamTwo { get; private set; }
        [Computed]
        public RankingSession? Tournament { get; private set; }
        [Computed]
        public SessionParticipant? Winner
        {
            get
            {
                if (!IsFinished)
                    return null;

                if (this.TeamOneGamePoints > this.TeamTwoGamePoints)
                    return TeamOne;
                else if (this.TeamOneGamePoints < this.TeamTwoGamePoints)
                    return TeamTwo;
                else
                    return null;
            }
        }
        [Computed]
        public SessionParticipant? Loser
        {
            get
            {
                if (!IsFinished)
                    return null;

                if (this.TeamOneGamePoints > this.TeamTwoGamePoints)
                    return TeamTwo;
                else if (this.TeamOneGamePoints < this.TeamTwoGamePoints)
                    return TeamOne;
                else
                    return null;
            }
        }

        [Computed]
        public int WinnerPoints
        {
            get
            {
                if (!IsFinished)
                    return 0;

                if (this.TeamOneGamePoints > this.TeamTwoGamePoints)
                    return TeamOneGamePoints;
                else if (this.TeamOneGamePoints < this.TeamTwoGamePoints)
                    return TeamTwoGamePoints;
                else
                    return 0;
            }
        }

        [Computed]
        public int LoserPoints
        {
            get
            {
                if (!IsFinished)
                    return 0;

                if (this.TeamOneGamePoints > this.TeamTwoGamePoints)
                    return TeamTwoGamePoints;
                else if (this.TeamOneGamePoints < this.TeamTwoGamePoints)
                    return TeamOneGamePoints;
                else
                    return 0;
            }
        }



        public void SetTournament(RankingSession? tour)
        {
            if (tour is null)
            {
                this.AddNotification("match.session_not_found", "Campeonato/Ranking invalido!");
                return;
            }

            TournamentId = tour.Id;
            Tournament = tour;
        }

        public void SetTeamOne(SessionParticipant? Team)
        {
            if (Team is null)
            {
                this.AddNotification("match.team_one_not_found", "Time 1 invalido!");
                return;
            }

            TeamOneId = Team.Id;
            TeamOne = Team;
        }

        public void SetTeamTwo(SessionParticipant? Team)
        {
            if (Team is null)
            {
                this.AddNotification("match.team_two_not_found", "Time 2 invalido!");
                return;
            }

            TeamTwoId = Team.Id;
            TeamTwo = Team;
        }

        /// <summary>Records that the match was created; call it once the match is valid.</summary>
        public void RecordCreated(DateTime now)
        {
            AddDomainEvent(new RankingGameCreatedEvent(UUId, Tournament!.UUId, TeamOne!.UUId, TeamTwo!.UUId, CreatePersonId, now));
        }

        /// <summary>Records a score update; <paramref name="wasFinished"/> is whether the match was finished before it.</summary>
        public void RecordUpdated(bool wasFinished, DateTime now)
        {
            AddDomainEvent(new RankingGameUpdatedEvent(UUId, Tournament!.UUId, IsFinished, TeamOne!.UUId, TeamTwo!.UUId,
                UpdatePersonId, !wasFinished && IsFinished, now));
        }

        public override void Disable(long IdUsuario)
        {
            IsDeleted = true;
            DeletePersonId = UpdatePersonId = (int)IdUsuario;
        }

        public override void Validate()
        {
            if (this.IsFinished && this.TeamOneGamePoints == this.TeamTwoGamePoints)
                this.AddNotification("match.finished_with_tied_score", "Não pode finalizar um Jogo com a mesma pontuação os dois times");
        }



    }
}
