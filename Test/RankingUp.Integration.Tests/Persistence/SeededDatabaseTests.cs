using Dapper;
using DotNet.Testcontainers.Builders;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using RankingUp.Infrastructure.Configuration;
using RankingUp.Infrastructure.Persistence;
using RankingUp.Infrastructure.Persistence.Migrations;
using RankingUp.Infrastructure.Persistence.Sports;
using Testcontainers.PostgreSql;

namespace RankingUp.Integration.Tests.Persistence;

/// <summary>
/// Builds the database through the same migrations `migrate --seed` runs in docker compose, then reads
/// it through the real Dapper path.
/// </summary>
[TestClass]
public class SeededDatabaseTests
{
    private const string Baseline = "RankingUp.Infrastructure.Persistence.Migrations.Scripts.0001_baseline.sql";
    private const string DemoData = "RankingUp.Infrastructure.Persistence.Migrations.Seed.0001_demo_data.sql";

    private static readonly PostgreSqlContainer Database = new PostgreSqlBuilder("postgres:17-alpine")
        // The image initializes on a temporary, socket-only server and then restarts:
        // ready means a TCP connection from here succeeds.
        .WithWaitStrategy(Wait.ForUnixContainer().UntilDatabaseIsAvailable(
            NpgsqlFactory.Instance, wait => wait.WithTimeout(TimeSpan.FromMinutes(2))))
        .Build();
    private static IReadOnlyList<string> _firstRun = [];

    [ClassInitialize]
    public static async Task StartDatabase(TestContext _)
    {
        await Database.StartAsync();
        _firstRun = DatabaseMigrator.Migrate(Database.GetConnectionString(), seed: true, NullLoggerFactory.Instance);
    }

    [ClassCleanup]
    public static ValueTask StopDatabase() => Database.DisposeAsync();

    [TestMethod]
    public async Task Migrations_are_recorded_in_schemaversions()
    {
        CollectionAssert.AreEqual(new[] { Baseline, DemoData }, _firstRun.ToArray());
        CollectionAssert.AreEqual(new[] { Baseline, DemoData }, (await AppliedScripts()).ToArray());
    }

    [TestMethod]
    public async Task Running_migrate_again_changes_nothing()
    {
        var before = await AppliedScripts();

        var secondRun = DatabaseMigrator.Migrate(Database.GetConnectionString(), seed: true, NullLoggerFactory.Instance);

        Assert.IsEmpty(secondRun);
        CollectionAssert.AreEqual(before.ToArray(), (await AppliedScripts()).ToArray());
    }

    [TestMethod]
    public async Task Seeded_sport_is_table_tennis()
    {
        var settings = new Settings
        {
            DatabaseContext = new DatabaseContext { ConnectionString = Database.GetConnectionString() }
        };
        await using var unitOfWork = new UnitOfWork(new DbFactory(settings));

        var sports = await new SportRepository(new DapperRepository(unitOfWork, TimeProvider.System)).GetAll();

        Assert.AreEqual("Table tennis", sports.Single().Name);
    }

    private static async Task<List<string>> AppliedScripts()
    {
        await using var connection = new NpgsqlConnection(Database.GetConnectionString());
        var names = await connection.QueryAsync<string>("SELECT scriptname FROM schemaversions ORDER BY schemaversionsid");
        return [.. names];
    }
}
