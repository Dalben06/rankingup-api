using RankingUp.Domain.Common.Messages;

namespace RankingUp.Domain.Sessions.Events
{
    public class RankingStartedEvent : DomainEvent
    {
        public RankingStartedEvent(Guid UUId, int UserId, DateTime timestamp) : base(UUId, UserId, timestamp)
        {
        }
    }
}
