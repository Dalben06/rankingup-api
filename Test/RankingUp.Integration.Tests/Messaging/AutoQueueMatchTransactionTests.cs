using Dapper;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using RankingUp.Api.Setup;
using RankingUp.Application.Common.Responses;
using RankingUp.Application.Matches.ViewModels;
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
/// The use cases that make an automatic-queue match create it inside their own unit of work (plan step 3.5): joining a
/// started session, starting a session with queued players and finishing a match. The main change and the match commit
/// together or not at all, and the domain events follow that single commit.
/// </summary>
/// <remarks>
/// Runs the API's own wiring (<see cref="DependencyInjection.RegisterServices"/>) against the migrated database; only the
/// SignalR side is replaced, by a recorder of the live updates. The match repository fails only once the test arms it,
/// so the setup can create matches normally.
/// </remarks>
[TestClass]
public class AutoQueueMatchTransactionTests
{
    private static readonly Guid DemoClub = Guid.Parse("11111111-1111-4111-8111-111111111111");
    private static readonly Guid DemoPlayerOne = Guid.Parse("22222222-2222-4222-8222-222222222221");
    private static readonly Guid DemoPlayerTwo = Guid.Parse("22222222-2222-4222-8222-222222222222");
    private static readonly PostgreSqlContainer Database = PostgresContainer.Create();

    private readonly RecordingLiveUpdates _liveUpdates = new();
    private readonly CommitCounter _commits = new();
    private readonly MatchInsertFailure _matchInsertFailure = new();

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
        await using var services = BuildServices();
        var session = await CreateAutoQueueSession(services);
        await StartSession(services, session);
        await AddPlayer(services, session, DemoPlayerOne);
        ResetRecorders();

        var result = await AddPlayer(services, session, DemoPlayerTwo);

        Assert.IsFalse(result.Notifications.HasNotifications);
        Assert.AreEqual(1, _commits.Count);
        Assert.AreEqual(2, await CountParticipants(session));
        Assert.AreEqual(2, await CountQueueEntries(session, deleted: true));
        Assert.AreEqual(0, await CountQueueEntries(session, deleted: false));
        Assert.AreEqual(1, await CountMatches(session));
        CollectionAssert.AreEqual(
            new[] { nameof(SignalrRankingEventType.PlayerAdded), nameof(SignalrRankingEventType.GameCreated) },
            _liveUpdates.EventTypes());
    }

    [TestMethod]
    public async Task Join_whose_automatic_match_fails_leaves_no_participant_queue_entry_or_match_and_publishes_no_event()
    {
        await using var services = BuildServices();
        var session = await CreateAutoQueueSession(services);
        await StartSession(services, session);
        await AddPlayer(services, session, DemoPlayerOne);
        ResetRecorders();
        _matchInsertFailure.Armed = true;

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => AddPlayer(services, session, DemoPlayerTwo));

        Assert.AreEqual(0, _commits.Count);
        Assert.AreEqual(1, await CountParticipants(session));
        Assert.AreEqual(1, await CountQueueEntries(session, deleted: false));
        Assert.AreEqual(0, await CountQueueEntries(session, deleted: true));
        Assert.AreEqual(0, await CountMatches(session));
        Assert.IsEmpty(_liveUpdates.Sent);
    }

    [TestMethod]
    public async Task Start_with_queued_players_writes_the_start_and_the_match_in_one_commit()
    {
        await using var services = BuildServices();
        var session = await CreateAutoQueueSession(services);
        await AddPlayer(services, session, DemoPlayerOne);
        await AddPlayer(services, session, DemoPlayerTwo);
        ResetRecorders();

        var result = await StartSession(services, session);

        Assert.IsFalse(result.Notifications.HasNotifications);
        Assert.AreEqual(1, _commits.Count);
        Assert.IsTrue(await IsStarted(session));
        Assert.AreEqual(0, await CountQueueEntries(session, deleted: false));
        Assert.AreEqual(1, await CountMatches(session));
        CollectionAssert.AreEqual(
            new[] { nameof(SignalrRankingEventType.RankingStarted), nameof(SignalrRankingEventType.GameCreated) },
            _liveUpdates.EventTypes());
    }

    [TestMethod]
    public async Task Start_whose_automatic_match_fails_leaves_the_session_not_started_and_publishes_no_event()
    {
        await using var services = BuildServices();
        var session = await CreateAutoQueueSession(services);
        await AddPlayer(services, session, DemoPlayerOne);
        await AddPlayer(services, session, DemoPlayerTwo);
        ResetRecorders();
        _matchInsertFailure.Armed = true;

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => StartSession(services, session));

        Assert.AreEqual(0, _commits.Count);
        Assert.IsFalse(await IsStarted(session));
        Assert.AreEqual(2, await CountQueueEntries(session, deleted: false));
        Assert.AreEqual(0, await CountQueueEntries(session, deleted: true));
        Assert.AreEqual(0, await CountMatches(session));
        Assert.IsEmpty(_liveUpdates.Sent);
    }

    [TestMethod]
    public async Task Start_whose_match_a_rule_blocks_still_starts_the_session_without_a_match()
    {
        await using var services = BuildServices();
        var session = await CreateAutoQueueSession(services);
        await AddPlayer(services, session, DemoPlayerOne);
        ResetRecorders();

        var result = await StartSession(services, session);

        Assert.IsFalse(result.Notifications.HasNotifications);
        Assert.AreEqual(1, _commits.Count);
        Assert.IsTrue(await IsStarted(session));
        Assert.AreEqual(1, await CountQueueEntries(session, deleted: false));
        Assert.AreEqual(0, await CountMatches(session));
        CollectionAssert.AreEqual(new[] { nameof(SignalrRankingEventType.RankingStarted) }, _liveUpdates.EventTypes());
    }

    [TestMethod]
    public async Task Finishing_a_match_writes_the_score_the_queue_entries_and_the_next_match_in_one_commit()
    {
        await using var services = BuildServices();
        var match = await CreateSessionWithAutomaticMatch(services);
        ResetRecorders();

        var result = await FinishMatch(services, match.Id);

        Assert.IsFalse(result.Notifications.HasNotifications);
        Assert.AreEqual(1, _commits.Count);
        Assert.IsTrue(await IsFinished(match.Id));
        Assert.AreEqual(0, await CountQueueEntries(match.SessionId, deleted: false));
        Assert.AreEqual(4, await CountQueueEntries(match.SessionId, deleted: true));
        Assert.AreEqual(2, await CountMatches(match.SessionId));
        CollectionAssert.AreEqual(
            new[]
            {
                nameof(SignalrRankingEventType.GameFinished), nameof(SignalrRankingEventType.RankingTable),
                nameof(SignalrRankingEventType.GameCreated),
            },
            _liveUpdates.EventTypes());
    }

    [TestMethod]
    public async Task Finishing_a_match_whose_next_match_fails_keeps_the_match_open_and_publishes_no_event()
    {
        await using var services = BuildServices();
        var match = await CreateSessionWithAutomaticMatch(services);
        ResetRecorders();
        _matchInsertFailure.Armed = true;

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => FinishMatch(services, match.Id));

        Assert.AreEqual(0, _commits.Count);
        Assert.IsFalse(await IsFinished(match.Id));
        Assert.AreEqual(0, await CountQueueEntries(match.SessionId, deleted: false));
        Assert.AreEqual(2, await CountQueueEntries(match.SessionId, deleted: true));
        Assert.AreEqual(1, await CountMatches(match.SessionId));
        Assert.IsEmpty(_liveUpdates.Sent);
    }

    private void ResetRecorders()
    {
        _liveUpdates.Sent.Clear();
        _commits.Count = 0;
    }

    private ServiceProvider BuildServices()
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
        services.AddSingleton<ISessionLiveUpdates>(_liveUpdates);
        services.AddScoped<IUnitOfWork>(provider =>
            new CountingUnitOfWork(provider.GetRequiredService<UnitOfWork>(), _commits));
        services.AddScoped<IMatchRepository>(provider =>
            new MatchRepositoryThatCanFailAfterInsert(provider.GetRequiredService<IBaseRepository>(), _matchInsertFailure));

        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
    }

    /// <summary>One scope per call, as one HTTP request.</summary>
    private static async Task<Guid> CreateAutoQueueSession(ServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var created = await scope.ServiceProvider.GetRequiredService<IRankingAppService>().CreateRanking(new RankingDetailViewModel
        {
            Name = $"Auto queue {Guid.NewGuid()}",
            Description = "Auto-queue match transaction test",
            SameInformationClub = true,
            ClubId = DemoClub,
            EventDate = new DateTime(2026, 12, 20, 18, 0, 0, DateTimeKind.Utc),
            EventHourStart = "18:00",
            EventHourEnd = "22:00",
            MatchSameTime = 1,
            AutoQueue = true,
            UserId = 1,
        });
        return created.Model!.Id;
    }

    private static async Task<NoContentResponse> StartSession(ServiceProvider services, Guid session)
    {
        await using var scope = services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IRankingAppService>().StartRanking(session, 1);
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

    /// <summary>A started session whose two players were paired into an automatic match when the second one joined.</summary>
    private static async Task<(Guid SessionId, Guid Id)> CreateSessionWithAutomaticMatch(ServiceProvider services)
    {
        var session = await CreateAutoQueueSession(services);
        await StartSession(services, session);
        await AddPlayer(services, session, DemoPlayerOne);
        await AddPlayer(services, session, DemoPlayerTwo);

        await using var scope = services.CreateAsyncScope();
        var games = await scope.ServiceProvider.GetRequiredService<IRankingGameService>().GetGames(session, false);
        return (session, games.Model!.Single().Id);
    }

    private static async Task<RequestResponse<RankingGameDetailViewModel>> FinishMatch(ServiceProvider services, Guid match)
    {
        await using var scope = services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IRankingGameService>().UpdateGame(new RankingGameDetailViewModel
        {
            Id = match,
            TeamOneGamePoints = 11,
            TeamTwoGamePoints = 5,
            IsFinished = true,
            UserId = 1,
        });
    }

    private static Task<int> CountParticipants(Guid session) => Count(
        "SELECT COUNT(*) FROM TournamentTeams JOIN Tournaments ON Tournaments.Id = TournamentTeams.TournamentId WHERE Tournaments.UUId = @id AND TournamentTeams.IsDeleted = FALSE",
        session);

    private static Task<int> CountQueueEntries(Guid session, bool deleted) => Count(
        $"SELECT COUNT(*) FROM RankingQueues JOIN Tournaments ON Tournaments.Id = RankingQueues.TournamentId WHERE Tournaments.UUId = @id AND RankingQueues.IsDeleted = {(deleted ? "TRUE" : "FALSE")}",
        session);

    private static Task<int> CountMatches(Guid session) => Count(
        "SELECT COUNT(*) FROM TournamentGames JOIN Tournaments ON Tournaments.Id = TournamentGames.TournamentId WHERE Tournaments.UUId = @id",
        session);

    private static async Task<bool> IsStarted(Guid session)
        => await Count("SELECT COUNT(*) FROM Tournaments WHERE UUId = @id AND StartDate IS NOT NULL", session) == 1;

    private static async Task<bool> IsFinished(Guid match)
        => await Count("SELECT COUNT(*) FROM TournamentGames WHERE UUId = @id AND IsFinished = TRUE", match) == 1;

    /// <remarks>Reads on a separate connection, so only committed rows count.</remarks>
    private static async Task<int> Count(string sql, Guid id)
    {
        await using var connection = new NpgsqlConnection(Database.GetConnectionString());
        return await connection.ExecuteScalarAsync<int>(sql, new { id });
    }

    private sealed class RecordingLiveUpdates : ISessionLiveUpdates
    {
        public List<(Guid SessionUUId, RankingUpdateSignalr Update)> Sent { get; } = [];

        public string?[] EventTypes() => Sent.Select(sent => sent.Update.EventType).ToArray();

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

    private sealed class MatchInsertFailure
    {
        public bool Armed { get; set; }
    }

    /// <summary>
    /// Once armed, writes the match for real and then fails: everything the use case wrote before is already in its
    /// transaction.
    /// </summary>
    private sealed class MatchRepositoryThatCanFailAfterInsert(IBaseRepository repository, MatchInsertFailure failure)
        : IMatchRepository
    {
        private readonly MatchRepository _inner = new(repository);

        public async Task<Match> InsertAsync(Match entity)
        {
            var inserted = await _inner.InsertAsync(entity);
            if (failure.Armed)
                throw new InvalidOperationException("Simulated failure while creating the automatic match.");
            return inserted;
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
