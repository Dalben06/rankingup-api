using DotNet.Testcontainers.Builders;
using Npgsql;
using RankingUp.Infrastructure.Configuration;
using RankingUp.Infrastructure.Persistence;
using RankingUp.Infrastructure.Persistence.Sports;
using Testcontainers.PostgreSql;

namespace RankingUp.Integration.Tests.Persistence;

/// <summary>Reads the seed through the real Dapper path, against the PostgreSQL that docker compose uses.</summary>
[TestClass]
public class SeededDatabaseTests
{
    private static readonly PostgreSqlContainer Database = new PostgreSqlBuilder("postgres:17-alpine")
        .WithResourceMapping(Script("recreate_database.sql"), FilePath.Of("/docker-entrypoint-initdb.d/001-schema.sql"))
        .WithResourceMapping(Script("seed_local_database.sql"), FilePath.Of("/docker-entrypoint-initdb.d/002-seed.sql"))
        // The image runs the init scripts on a temporary, socket-only server and then restarts:
        // ready means a TCP connection from here succeeds.
        .WithWaitStrategy(Wait.ForUnixContainer().UntilDatabaseIsAvailable(
            NpgsqlFactory.Instance, wait => wait.WithTimeout(TimeSpan.FromMinutes(2))))
        .Build();

    [ClassInitialize]
    public static Task StartDatabase(TestContext _) => Database.StartAsync();

    [ClassCleanup]
    public static ValueTask StopDatabase() => Database.DisposeAsync();

    [TestMethod]
    public async Task Seeded_sport_is_table_tennis()
    {
        var settings = new Settings
        {
            DatabaseContext = new DatabaseContext { ConnectionString = Database.GetConnectionString() }
        };
        using var repository = new DapperRepository(new DbContext(new DbFactory(settings)), TimeProvider.System);

        var sports = await new SportRepository(repository).GetAll();

        Assert.AreEqual("Table tennis", sports.Single().Name);
    }

    private static FilePath Script(string fileName) =>
        FilePath.Of(Path.Combine(AppContext.BaseDirectory, "Scripts", fileName));
}
