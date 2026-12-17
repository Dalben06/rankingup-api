using RankingUp.Domain.Common.Messages;

namespace RankingUp.Domain.Sessions.Events
{
    public class RankingUpdateSignalr : Event
    {
        public string? EventType { get; set; }
        public object? Data { get; set; }
        public RankingUpdateSignalr(Guid UUId, SignalrRankingEventType type, object? data, DateTime timestamp) : base(timestamp)
        {
            this.UUId = UUId;
            this.EventType = type.ToString();
            this.Data = data;
        }
    }
}
