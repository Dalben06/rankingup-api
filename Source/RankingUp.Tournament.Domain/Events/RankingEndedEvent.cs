using RankingUp.Domain.Common.Messages;

namespace RankingUp.Tournament.Domain.Events
{
    public class RankingEndedEvent : DomainEvent
    {
        public RankingEndedEvent(Guid UUId, int UserId, DateTime timestamp) : base(UUId, UserId, timestamp)
        {
        }
    }
}
