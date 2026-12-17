namespace RankingUp.Domain.Common.Messages
{
    public abstract class DomainEvent : Event
    {
        public int UserId { get; set; }
        public DomainEvent(Guid UUId, int userId, DateTime timestamp) : base(timestamp)
        {
            this.UUId = UUId;
            UserId = userId;
        }
    }
}
