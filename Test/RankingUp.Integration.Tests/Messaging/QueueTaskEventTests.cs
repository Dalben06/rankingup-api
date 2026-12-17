using RankingUp.Domain.Sessions.Events;
using RankingUp.Infrastructure.Messaging;

namespace RankingUp.Integration.Tests.Messaging;

[TestClass]
public class QueueTaskEventTests
{
    private static readonly DateTime Now = new(2026, 12, 17, 20, 0, 0, DateTimeKind.Utc);

    [TestMethod]
    public void Events_come_out_in_the_order_they_were_queued()
    {
        var queue = new QueueTaskEvent();
        var started = new RankingStartedEvent(Guid.NewGuid(), 1, Now);
        var ended = new RankingEndedEvent(Guid.NewGuid(), 1, Now);

        queue.Enqueue(started);
        queue.Enqueue(ended);

        Assert.IsTrue(queue.TryDequeue(out var first));
        Assert.AreSame(started, first);
        Assert.IsTrue(queue.TryDequeue(out var second));
        Assert.AreSame(ended, second);
    }

    [TestMethod]
    public void An_empty_queue_returns_nothing()
    {
        var queue = new QueueTaskEvent();

        Assert.IsFalse(queue.TryDequeue(out var none));
        Assert.IsNull(none);
    }
}
