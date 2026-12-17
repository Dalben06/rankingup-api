using RankingUp.Domain.Common.Messages;

namespace RankingUp.Domain.Sessions.Events
{
    public class RankingEndedEvent : DomainEvent
    {
        public RankingEndedEvent(Guid UUId, int UserId, DateTime timestamp) : base(UUId, UserId, timestamp)
        {
        }
    }
}
