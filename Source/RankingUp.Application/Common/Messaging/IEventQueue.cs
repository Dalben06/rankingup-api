using RankingUp.Domain.Common.Messages;

namespace RankingUp.Application.Common.Messaging
{
    /// <summary>
    /// Queues an event for its handlers to run after the request, in the background. Replaced in plan step 3.3 by
    /// dispatching domain events after the commit.
    /// </summary>
    public interface IEventQueue
    {
        void Enqueue(Event @event);
    }
}
