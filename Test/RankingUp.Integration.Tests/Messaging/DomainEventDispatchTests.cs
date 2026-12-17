using Dapper;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using RankingUp.Api.Setup;
using RankingUp.Application.Common.Responses;
using RankingUp.Application.Sessions;
using RankingUp.Application.Sessions.Events;
using RankingUp.Application.Sessions.Services;
using RankingUp.Application.Sessions.ViewModels;
using RankingUp.Domain.Sessions;
using RankingUp.Domain.Sessions.Events;
using RankingUp.Infrastructure.Persistence;
using RankingUp.Infrastructure.Persistence.Migrations;
using RankingUp.Infrastructure.Persistence.Sessions;
using RankingUp.Integration.Tests.Persistence;
using Testcontainers.PostgreSql;

namespace RankingUp.Integration.Tests.Messaging;

/// <summary>
/// Domain events are published after the commit (plan step 3.3, tech plan decision 7): a rolled-back use case
/// publishes nothing, and a handler that fails after the commit is logged without failing the request.
/// </summary>
/// <remarks>
/// Runs the API's own wiring (<see cref="DependencyInjection.RegisterServices"/>) against the migrated database; only the
/// SignalR side is replaced, by a recorder of the live updates.
/// </remarks>
[TestClass]
public class DomainEventDispatchTests
{
    private static readonly Guid DemoClub = Guid.Parse("11111111-1111-4111-8111-111111111111");
    private static readonly Guid DemoPlayer = Guid.Parse("22222222-2222-4222-8222-222222222221");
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
    public async Task AddPlayer_commits_the_player_and_the_queue_entry_then_publishes_the_event()
    {
        var liveUpdates = new RecordingLiveUpdates();
        await using var services = BuildServices(liveUpdates);
        var session = await CreateSession(services);

        var result = await AddDemoPlayer(services, session);

        Assert.IsFalse(result.Notificacoes.HasNotifications);
        Assert.AreEqual(1, await CountParticipants(session));
        Assert.AreEqual(1, await CountQueueEntries(session));
        Assert.HasCount(1, liveUpdates.Sent);
        Assert.AreEqual(nameof(SignalrRankingEventType.PlayerAdded), liveUpdates.Sent[0].Update.EventType);
        Assert.AreEqual(session, liveUpdates.Sent[0].SessionUUId);
    }

    [TestMethod]
    public async Task AddPlayer_that_rolls_back_publishes_no_event()
    {
        var liveUpdates = new RecordingLiveUpdates();
        await using var services = BuildServices(liveUpdates, failQueueInsert: true);
        var session = await CreateSession(services);

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => AddDemoPlayer(services, session));

        Assert.AreEqual(0, await CountParticipants(session));
        Assert.AreEqual(0, await CountQueueEntries(session));
        Assert.IsEmpty(liveUpdates.Sent);
    }

    [TestMethod]
    public async Task A_handler_that_fails_after_the_commit_is_logged_and_the_request_still_succeeds()
    {
        var liveUpdates = new RecordingLiveUpdates { Fail = true };
        var logs = new RecordingLoggerProvider();
        await using var services = BuildServices(liveUpdates, logs: logs);
        var session = await CreateSession(services);

        var result = await AddDemoPlayer(services, session);

        Assert.IsFalse(result.Notificacoes.HasNotifications);
        Assert.AreEqual(1, await CountParticipants(session));
        Assert.AreEqual(1, await CountQueueEntries(session));
        var error = logs.Entries.Single(entry => entry.Level == LogLevel.Error);
        StringAssert.Contains(error.Message, nameof(PlayerInRankingEvent));
        Assert.IsInstanceOfType<InvalidOperationException>(error.Exception);
    }

    private static ServiceProvider BuildServices(RecordingLiveUpdates liveUpdates, bool failQueueInsert = false,
        RecordingLoggerProvider? logs = null)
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
        services.AddLogging(logging =>
        {
            if (logs is not null)
                logging.AddProvider(logs);
        });
        services.RegisterServices(configuration);
        services.AddSingleton<ISessionLiveUpdates>(liveUpdates);
        if (failQueueInsert)
            services.AddScoped<ISessionQueueEntryRepository>(provider =>
                new QueueRepositoryThatFailsAfterInsert(provider.GetRequiredService<IBaseRepository>()));

        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
    }

    /// <summary>One scope per call, as one HTTP request.</summary>
    private static async Task<Guid> CreateSession(ServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var created = await scope.ServiceProvider.GetRequiredService<IRankingAppService>().CreateRanking(new RankingDetailViewModel
        {
            Name = $"Events {Guid.NewGuid()}",
            Description = "Domain event dispatch test",
            SameInformationClub = true,
            ClubUUId = DemoClub,
            EventDate = new DateTime(2026, 12, 20, 18, 0, 0, DateTimeKind.Utc),
            EventHourStart = "18:00",
            EventHourEnd = "22:00",
            MatchSameTime = 1,
            UserId = 1,
        });
        return created.Model!.UUId;
    }

    private static async Task<RequestResponse<RankingPlayerViewModel>> AddDemoPlayer(
        ServiceProvider services, Guid session)
    {
        await using var scope = services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IRankingPlayerService>().AddPlayer(new RankingPlayerViewModel
        {
            PlayerUUId = DemoPlayer,
            TournamentUUId = session,
            UserId = 1,
        });
    }

    private static Task<int> CountParticipants(Guid session) => Count(
        "SELECT COUNT(*) FROM TournamentTeams JOIN Tournaments ON Tournaments.Id = TournamentTeams.TournamentId WHERE Tournaments.UUId = @session",
        session);

    private static Task<int> CountQueueEntries(Guid session) => Count(
        "SELECT COUNT(*) FROM RankingQueues JOIN Tournaments ON Tournaments.Id = RankingQueues.TournamentId WHERE Tournaments.UUId = @session AND RankingQueues.IsDeleted = FALSE",
        session);

    /// <remarks>Reads on a separate connection, so only committed rows count.</remarks>
    private static async Task<int> Count(string sql, Guid session)
    {
        await using var connection = new NpgsqlConnection(Database.GetConnectionString());
        return await connection.ExecuteScalarAsync<int>(sql, new { session });
    }

    private sealed class RecordingLiveUpdates : ISessionLiveUpdates
    {
        public bool Fail { get; init; }
        public List<(Guid SessionUUId, RankingUpdateSignalr Update)> Sent { get; } = [];

        public Task SendAsync(Guid sessionUUId, RankingUpdateSignalr update)
        {
            if (Fail)
                throw new InvalidOperationException("Simulated SignalR failure after the commit.");

            Sent.Add((sessionUUId, update));
            return Task.CompletedTask;
        }
    }

    /// <summary>Writes the queue entry for real, then fails: the participant and the entry are both already written.</summary>
    private sealed class QueueRepositoryThatFailsAfterInsert(IBaseRepository repository) : ISessionQueueEntryRepository
    {
        private readonly SessionQueueEntryRepository _inner = new(repository);

        public async Task<SessionQueueEntry> InsertAsync(SessionQueueEntry entity)
        {
            await _inner.InsertAsync(entity);
            throw new InvalidOperationException("Simulated failure halfway through the use case.");
        }

        public Task<bool> DeleteAsync(SessionQueueEntry entity) => _inner.DeleteAsync(entity);
        public Task<IEnumerable<SessionQueueEntry>> GetByTournamentIdOrderByCreateDate(Guid Id)
            => _inner.GetByTournamentIdOrderByCreateDate(Id);
    }

    private sealed record LogEntry(LogLevel Level, string Message, Exception? Exception);

    private sealed class RecordingLoggerProvider : ILoggerProvider, ILogger
    {
        public List<LogEntry> Entries { get; } = [];

        public ILogger CreateLogger(string categoryName) => this;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            lock (Entries)
                Entries.Add(new LogEntry(logLevel, formatter(state, exception), exception));
        }

        public void Dispose()
        {
        }
    }
}
