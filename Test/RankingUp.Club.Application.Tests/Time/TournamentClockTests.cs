using RankingUp.Tournament.Domain.Entities;
using RankingUp.Tournament.Domain.Events;

namespace RankingUp.Club.Application.Tests.Time;

[TestClass]
public class TournamentClockTests
{
    private static readonly DateTimeOffset FridayNight = new(2026, 12, 18, 22, 0, 0, TimeSpan.Zero);

    [TestMethod]
    public void Start_and_finish_dates_come_from_the_injected_clock_in_utc()
    {
        var clock = new FakeTimeProvider(FridayNight);
        var tournament = new Tournaments();

        tournament.StartEvent(1, clock.GetUtcNow().UtcDateTime);
        clock.Advance(TimeSpan.FromHours(2));
        tournament.FinishEvent(1, clock.GetUtcNow().UtcDateTime);

        Assert.AreEqual(FridayNight.UtcDateTime, tournament.StartDate);
        Assert.AreEqual(FridayNight.AddHours(2).UtcDateTime, tournament.FinishDate);
        Assert.AreEqual(DateTimeKind.Utc, tournament.StartDate!.Value.Kind);
    }

    [TestMethod]
    public void Event_timestamp_comes_from_the_injected_clock()
    {
        var clock = new FakeTimeProvider(FridayNight);

        var started = new RankingStartedEvent(Guid.NewGuid(), 1, clock.GetUtcNow().UtcDateTime);

        Assert.AreEqual(FridayNight.UtcDateTime, started.Timestamp);
    }
}
