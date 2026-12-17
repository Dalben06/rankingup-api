using RankingUp.Domain.Common.Messages;

namespace RankingUp.Tournament.Domain.Events
{
    public class RankingStartedEvent : DomainEvent
    {
        public RankingStartedEvent(Guid UUId, int UserId, DateTime timestamp) : base(UUId, UserId, timestamp)
        {
        }
    }
}
