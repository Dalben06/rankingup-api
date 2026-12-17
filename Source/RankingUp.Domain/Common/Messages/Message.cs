namespace RankingUp.Domain.Common.Messages
{
    public abstract class Message
    {
        public string MessageType { get; protected set; }
        public Guid UUId { get; protected set; }
        public DateTime Timestamp { get; set; }

        protected Message(DateTime timestamp)
        {
            MessageType = GetType().Name;
            Timestamp = timestamp;
        }
    }
}
