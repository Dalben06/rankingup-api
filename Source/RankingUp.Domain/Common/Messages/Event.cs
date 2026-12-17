using MediatR;

namespace RankingUp.Domain.Common.Messages
{
    public abstract class Event : Message, INotification
    {
        protected Event(DateTime timestamp) : base(timestamp)
        {
        }
    }
}
