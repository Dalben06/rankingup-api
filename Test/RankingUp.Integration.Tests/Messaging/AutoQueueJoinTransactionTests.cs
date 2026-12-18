using Dapper;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using RankingUp.Api.Setup;
using RankingUp.Application.Common.Responses;
using RankingUp.Application.Sessions;
using RankingUp.Application.Sessions.Events;
using RankingUp.Application.Sessions.Services;
using RankingUp.Application.Sessions.ViewModels;
using RankingUp.Domain.Common.Repositories;
using RankingUp.Domain.Matches;
using RankingUp.Domain.Sessions;
using RankingUp.Domain.Sessions.Events;
using RankingUp.Infrastructure.Persistence;
using RankingUp.Infrastructure.Persistence.Matches;
using RankingUp.Infrastructure.Persistence.Migrations;
using RankingUp.Integration.Tests.Persistence;
using Testcontainers.PostgreSql;

namespace RankingUp.Integration.Tests.Messaging;

/// <summary>
/// Joining a started automatic-queue session creates the automatic match inside the join's own unit of work (plan step
/// 3.5): participant, queue entries and match commit together or not at all, and the domain events follow that single
/// commit.
/// </summary>
/// <remarks>
/// Runs the API's own wiring (<see cref="DependencyInjection.RegisterServices"/>) against the migrated database; only the
/// SignalR side is replaced, by a recorder of the live updates.
/// </remarks>
[TestClass]
public class AutoQueueJoinTransactionTests
{
    private static readonly Guid DemoClub = Guid.Parse("11111111-1111-4111-8111-111111111111");
    private static readonly Guid DemoPlayerOne = Guid.Parse("22222222-2222-4222-8222-222222222221");
    private static readonly Guid DemoPlayerTwo = Guid.Parse("22222222-2222-4222-8222-222222222222");
    private static readonly PostgreSqlContainer Database = PostgresContainer.Create();

    [ClassInitialize]
    public static async Task StartDatabase(TestContext _)
    {
        await Database.StartAsync();
        DatabaseMigrator.Migrate(Database.GetConnectionString(), seed: true, NullLoggerFactory.Instance);
    }

    [ClassCleanup]
    public static ValueTask StopDatabase() => Database.DisposeAsync();

    [TestMethod]
    public async Task Join_that_fills_the_queue_writes_participant_queue_entries_and_match_in_one_commit()
    {
        var liveUpdates = new RecordingLiveUpdates();
        var commits = new CommitCounter();
        await using var services = BuildServices(liveUpdates, commits);
        var session = await CreateStartedAutoQueueSession(services);
        await AddPlayer(services, session, DemoPlayerOne);
        liveUpdates.Sent.Clear();
        commits.Count = 0;

        var result = await AddPlayer(services, session, DemoPlayerTwo);

        Assert.IsFalse(result.Notifications.HasNotifications);
        Assert.AreEqual(1, commits.Count);
        Assert.AreEqual(2, await CountParticipants(session));
        Assert.AreEqual(2, await CountQueueEntries(session, deleted: true));
        Assert.AreEqual(0, await CountQueueEntries(session, deleted: false));
        Assert.AreEqual(1, await CountMatches(session));
        CollectionAssert.AreEqual(
            new[] { nameof(SignalrRankingEventType.PlayerAdded), nameof(SignalrRankingEventType.GameCreated) },
            liveUpdates.Sent.Select(sent => sent.Update.EventType).ToArray());
    }

    [TestMethod]
    public async Task Join_whose_automatic_match_fails_leaves_no_participant_queue_entry_or_match_and_publishes_no_event()
    {
        var liveUpdates = new RecordingLiveUpdates();
        await using var services = BuildServices(liveUpdates, failMatchInsert: true);
        var session = await CreateStartedAutoQueueSession(services);
        await AddPlayer(services, session, DemoPlayerOne);
        liveUpdates.Sent.Clear();

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => AddPlayer(services, session, DemoPlayerTwo));

        Assert.AreEqual(1, await CountParticipants(session));
        Assert.AreEqual(1, await CountQueueEntries(session, deleted: false));
        Assert.AreEqual(0, await CountQueueEntries(session, deleted: true));
        Assert.AreEqual(0, await CountMatches(session));
        Assert.IsEmpty(liveUpdates.Sent);
    }

    private static ServiceProvider BuildServices(RecordingLiveUpdates liveUpdates, CommitCounter? commits = null,
        bool failMatchInsert = false)
    {
        // MediatR registers the handlers of the loaded RankingUp assemblies.
        _ = typeof(SessionLiveUpdatesHandler).Assembly;

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["DatabaseContext:ConnectionString"] = Database.GetConnectionString(),
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.RegisterServices(configuration);
        services.AddSingleton<ISessionLiveUpdates>(liveUpdates);
        if (commits is not null)
            services.AddScoped<IUnitOfWork>(provider =>
                new CountingUnitOfWork(provider.GetRequiredService<UnitOfWork>(), commits));
        if (failMatchInsert)
            services.AddScoped<IMatchRepository>(provider =>
                new MatchRepositoryThatFailsAfterInsert(provider.GetRequiredService<IBaseRepository>()));

        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
    }

    /// <summary>One scope per call, as one HTTP request.</summary>
    private static async Task<Guid> CreateStartedAutoQueueSession(ServiceProvider services)
    {
        Guid session;
        await using (var scope = services.CreateAsyncScope())
        {
            var created = await scope.ServiceProvider.GetRequiredService<IRankingAppService>().CreateRanking(new RankingDetailViewModel
            {
                Name = $"Auto queue {Guid.NewGuid()}",
                Description = "Auto-queue join transaction test",
                SameInformationClub = true,
                ClubId = DemoClub,
                EventDate = new DateTime(2026, 12, 20, 18, 0, 0, DateTimeKind.Utc),
                EventHourStart = "18:00",
                EventHourEnd = "22:00",
                MatchSameTime = 1,
                AutoQueue = true,
                UserId = 1,
            });
            session = created.Model!.Id;
        }

        await using (var scope = services.CreateAsyncScope())
        {
            var started = await scope.ServiceProvider.GetRequiredService<IRankingAppService>().StartRanking(session, 1);
            Assert.IsFalse(started.Notifications.HasNotifications);
        }

        return session;
    }

    private static async Task<RequestResponse<RankingPlayerViewModel>> AddPlayer(
        ServiceProvider services, Guid session, Guid player)
    {
        await using var scope = services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IRankingPlayerService>().AddPlayer(new RankingPlayerViewModel
        {
            PlayerId = player,
            SessionId = session,
            UserId = 1,
        });
    }

    private static Task<int> CountParticipants(Guid session) => Count(
        "SELECT COUNT(*) FROM TournamentTeams JOIN Tournaments ON Tournaments.Id = TournamentTeams.TournamentId WHERE Tournaments.UUId = @session AND TournamentTeams.IsDeleted = FALSE",
        session);

    private static Task<int> CountQueueEntries(Guid session, bool deleted) => Count(
        $"SELECT COUNT(*) FROM RankingQueues JOIN Tournaments ON Tournaments.Id = RankingQueues.TournamentId WHERE Tournaments.UUId = @session AND RankingQueues.IsDeleted = {(deleted ? "TRUE" : "FALSE")}",
        session);

    private static Task<int> CountMatches(Guid session) => Count(
        "SELECT COUNT(*) FROM TournamentGames JOIN Tournaments ON Tournaments.Id = TournamentGames.TournamentId WHERE Tournaments.UUId = @session",
        session);

    /// <remarks>Reads on a separate connection, so only committed rows count.</remarks>
    private static async Task<int> Count(string sql, Guid session)
    {
        await using var connection = new NpgsqlConnection(Database.GetConnectionString());
        return await connection.ExecuteScalarAsync<int>(sql, new { session });
    }

    private sealed class RecordingLiveUpdates : ISessionLiveUpdates
    {
        public List<(Guid SessionUUId, RankingUpdateSignalr Update)> Sent { get; } = [];

        public Task SendAsync(Guid sessionUUId, RankingUpdateSignalr update)
        {
            Sent.Add((sessionUUId, update));
            return Task.CompletedTask;
        }
    }

    private sealed class CommitCounter
    {
        public int Count { get; set; }
    }

    private sealed class CountingUnitOfWork(UnitOfWork inner, CommitCounter commits) : IUnitOfWork
    {
        public Task BeginTransactionAsync(CancellationToken cancellationToken = default)
            => inner.BeginTransactionAsync(cancellationToken);

        public async Task CommitAsync(CancellationToken cancellationToken = default)
        {
            await inner.CommitAsync(cancellationToken);
            commits.Count++;
        }
    }

    /// <summary>Writes the match for real, then fails: participant, queue changes and match are all already written.</summary>
    private sealed class MatchRepositoryThatFailsAfterInsert(IBaseRepository repository) : IMatchRepository
    {
        private readonly MatchRepository _inner = new(repository);

        public async Task<Match> InsertAsync(Match entity)
        {
            await _inner.InsertAsync(entity);
            throw new InvalidOperationException("Simulated failure while creating the automatic match.");
        }

        public Task<Match?> GetById(Guid Id) => _inner.GetById(Id);
        public Task<Match?> GetById(int Id) => _inner.GetById(Id);
        public Task<bool> UpdateAsync(Match entity) => _inner.UpdateAsync(entity);
        public Task<bool> DeleteAsync(Match entity) => _inner.DeleteAsync(entity);
        public Task<IEnumerable<Match>> GetAllGamesByTournamentId(Guid Id) => _inner.GetAllGamesByTournamentId(Id);
        public Task<Match?> GetGameNotFinishByTeamAndTournamentId(Guid tour, Guid teamId)
            => _inner.GetGameNotFinishByTeamAndTournamentId(tour, teamId);
        public Task<IEnumerable<Match>> GetGameNotFinishTournamentId(Guid tour) => _inner.GetGameNotFinishTournamentId(tour);
    }
}
