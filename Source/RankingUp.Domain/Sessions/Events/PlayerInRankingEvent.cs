using RankingUp.Domain.Common.Messages;

namespace RankingUp.Domain.Sessions.Events
{
    public class PlayerInRankingEvent : DomainEvent
    {
        public PlayerInRankingEvent(Guid UUId, Guid tournamentUUId, int UserId, PlayerRankingActionEnum playerRankingActionEnum, DateTime timestamp) : base(UUId, UserId, timestamp)
        {
            TournamentUUId = tournamentUUId;
            Action = playerRankingActionEnum;
        }

        public Guid TournamentUUId { get; private set; }
        public PlayerRankingActionEnum Action { get; private set; }
    }
}
