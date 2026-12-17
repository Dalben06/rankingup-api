namespace RankingUp.Core.Messages.IntegrationEvents
{
    public abstract class IntegrationEvent : Event
    {
        protected IntegrationEvent(DateTime timestamp) : base(timestamp)
        {
        }
    }
}
