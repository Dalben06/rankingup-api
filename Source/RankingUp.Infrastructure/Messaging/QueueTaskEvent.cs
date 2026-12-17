using RankingUp.Application.Common.Messaging;
using RankingUp.Domain.Common.Messages;
using System.Diagnostics.CodeAnalysis;

namespace RankingUp.Infrastructure.Messaging
{
    /// <summary>
    /// In-memory, first-in first-out event queue read by <see cref="QueueHostedTaskService"/>. Registered as a singleton;
    /// not durable across restarts.
    /// </summary>
    public sealed class QueueTaskEvent : IEventQueue
    {
        private readonly object _queueLock = new();
        private readonly List<Event> _queueTask = [];

        public void Enqueue(Event @event)
        {
            lock (_queueLock)
                _queueTask.Add(@event);
        }

        public bool TryDequeue([MaybeNullWhen(false)] out Event @event)
        {
            lock (_queueLock)
            {
                if (_queueTask.Count == 0)
                {
                    @event = null;
                    return false;
                }

                @event = _queueTask[0];
                _queueTask.RemoveAt(0);
                return true;
            }
        }
    }
}
