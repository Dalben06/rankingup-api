using Dapper;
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
    private const string Users = "RankingUp.Infrastructure.Persistence.Migrations.Scripts.0002_users.sql";
    private const string TableTennis = "RankingUp.Infrastructure.Persistence.Migrations.Scripts.0003_sport_table_tennis.sql";
    private const string DemoData = "RankingUp.Infrastructure.Persistence.Migrations.Seed.0001_demo_data.sql";

    private static readonly PostgreSqlContainer Database = PostgresContainer.Create();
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
        CollectionAssert.AreEqual(new[] { Baseline, Users, TableTennis, DemoData }, _firstRun.ToArray());
        CollectionAssert.AreEqual(new[] { Baseline, Users, TableTennis, DemoData }, (await AppliedScripts()).ToArray());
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
        var sports = await SportNames(Database.GetConnectionString());

        CollectionAssert.AreEqual(new[] { "Table tennis" }, sports.ToArray());
    }

    [TestMethod]
    public async Task Without_the_demo_data_the_only_sport_is_still_table_tennis()
    {
        await using var empty = PostgresContainer.Create();
        await empty.StartAsync();

        var applied = DatabaseMigrator.Migrate(empty.GetConnectionString(), seed: false, NullLoggerFactory.Instance);

        CollectionAssert.AreEqual(new[] { Baseline, Users, TableTennis }, applied.ToArray());
        CollectionAssert.AreEqual(new[] { "Table tennis" }, (await SportNames(empty.GetConnectionString())).ToArray());
    }

    private static async Task<List<string>> SportNames(string connectionString)
    {
        var settings = new Settings { DatabaseContext = new DatabaseContext { ConnectionString = connectionString } };
        await using var unitOfWork = new UnitOfWork(new DbFactory(settings));
        var sports = await new SportRepository(new DapperRepository(unitOfWork, TimeProvider.System)).GetAll();
        return [.. sports.Select(sport => sport.Name)];
    }

    private static async Task<List<string>> AppliedScripts()
    {
        await using var connection = new NpgsqlConnection(Database.GetConnectionString());
        var names = await connection.QueryAsync<string>("SELECT scriptname FROM schemaversions ORDER BY schemaversionsid");
        return [.. names];
    }
}
