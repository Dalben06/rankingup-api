using RankingUp.Domain.Sessions;
using RankingUp.Domain.Sessions.Events;

namespace RankingUp.Domain.Tests.Time;

[TestClass]
public class RankingSessionClockTests
{
    private static readonly DateTimeOffset FridayNight = new(2026, 12, 18, 22, 0, 0, TimeSpan.Zero);

    [TestMethod]
    public void Start_and_finish_dates_come_from_the_injected_clock_in_utc()
    {
        var clock = new FakeTimeProvider(FridayNight);
        var session = new RankingSession();

        session.StartEvent(1, clock.GetUtcNow().UtcDateTime);
        clock.Advance(TimeSpan.FromHours(2));
        session.FinishEvent(1, clock.GetUtcNow().UtcDateTime);

        Assert.AreEqual(FridayNight.UtcDateTime, session.StartDate);
        Assert.AreEqual(FridayNight.AddHours(2).UtcDateTime, session.FinishDate);
        Assert.AreEqual(DateTimeKind.Utc, session.StartDate!.Value.Kind);
    }

    [TestMethod]
    public void Event_timestamp_comes_from_the_injected_clock()
    {
        var clock = new FakeTimeProvider(FridayNight);

        var started = new RankingStartedEvent(Guid.NewGuid(), 1, clock.GetUtcNow().UtcDateTime);

        Assert.AreEqual(FridayNight.UtcDateTime, started.Timestamp);
    }
}
