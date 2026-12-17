using Dapper;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using RankingUp.Api.Setup;
using RankingUp.Application.Clubs.Services;
using RankingUp.Application.Clubs.ViewModels;
using RankingUp.Domain.Clubs;
using RankingUp.Infrastructure.Configuration;
using RankingUp.Infrastructure.Persistence;
using RankingUp.Infrastructure.Persistence.Clubs;
using RankingUp.Infrastructure.Persistence.Migrations;
using RankingUp.Infrastructure.Persistence.Sports;
using Testcontainers.PostgreSql;

namespace RankingUp.Integration.Tests.Persistence;

/// <summary>
/// One connection and one explicit transaction per use case (plan step 3.2, tech plan decision 22): a write use case
/// that fails halfway leaves no row written.
/// </summary>
[TestClass]
public class UnitOfWorkTests
{
    private static readonly Guid TableTennis = Guid.Parse("bec6d441-53aa-42aa-b420-2ef3f18868d2");
    private static readonly PostgreSqlContainer Database = PostgresContainer.Create();

    [ClassInitialize]
    public static async Task StartDatabase(TestContext _)
    {
        new ServiceCollection().RegisterDapperTypeHandlers();
        await Database.StartAsync();
        DatabaseMigrator.Migrate(Database.GetConnectionString(), seed: true, NullLoggerFactory.Instance);
    }

    [ClassCleanup]
    public static ValueTask StopDatabase() => Database.DisposeAsync();

    [TestMethod]
    public async Task CreateClub_commits_the_club_and_its_sport()
    {
        var name = $"Committed {Guid.NewGuid()}";

        await using (var unitOfWork = NewUnitOfWork())
        {
            var repository = new DapperRepository(unitOfWork, TimeProvider.System);
            await NewClubService(unitOfWork, repository, new ClubSportRepository(repository)).CreateClub(NewClub(name));
        }

        Assert.AreEqual(1, await CountClubs(name));
        Assert.AreEqual(1, await CountClubSports(name));
    }

    [TestMethod]
    public async Task CreateClub_that_fails_halfway_leaves_no_row_written()
    {
        var name = $"Rolled back {Guid.NewGuid()}";

        await using (var unitOfWork = NewUnitOfWork())
        {
            var repository = new DapperRepository(unitOfWork, TimeProvider.System);
            var service = NewClubService(unitOfWork, repository, new ClubSportRepositoryThatFailsAfterInsert(repository));

            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => service.CreateClub(NewClub(name)));
        }

        Assert.AreEqual(0, await CountClubs(name));
        Assert.AreEqual(0, await CountClubSports(name));
    }

    private static UnitOfWork NewUnitOfWork() => new(new DbFactory(new Settings
    {
        DatabaseContext = new DatabaseContext { ConnectionString = Database.GetConnectionString() }
    }));

    private static ClubAppService NewClubService(UnitOfWork unitOfWork, DapperRepository repository, IClubSportRepository clubSports)
        => new(new ClubRepository(repository), clubSports, new SportRepository(repository), unitOfWork);

    private static CreateClubViewModel NewClub(string name) => new()
    {
        Name = name,
        Description = "Unit of work test",
        UserId = 1,
        SportsUUId = [TableTennis],
    };

    private static Task<int> CountClubs(string name)
        => Count("SELECT COUNT(*) FROM Clubs WHERE Name = @name", name);

    private static Task<int> CountClubSports(string name)
        => Count("SELECT COUNT(*) FROM ClubSports JOIN Clubs ON Clubs.Id = ClubSports.ClubId WHERE Clubs.Name = @name", name);

    /// <remarks>Reads on a separate connection, so only committed rows count.</remarks>
    private static async Task<int> Count(string sql, string name)
    {
        await using var connection = new NpgsqlConnection(Database.GetConnectionString());
        return await connection.ExecuteScalarAsync<int>(sql, new { name });
    }

    /// <summary>Writes the club's sport for real, then fails: the club and its sport are both already written.</summary>
    private sealed class ClubSportRepositoryThatFailsAfterInsert(IBaseRepository repository) : IClubSportRepository
    {
        private readonly ClubSportRepository _inner = new(repository);

        public async Task<ClubSport> InsertAsync(ClubSport entity)
        {
            await _inner.InsertAsync(entity);
            throw new InvalidOperationException("Simulated failure halfway through the use case.");
        }

        public Task<bool> UpdateAsync(ClubSport entity) => _inner.UpdateAsync(entity);
        public Task<bool> DeleteAsync(ClubSport entity) => _inner.DeleteAsync(entity);
        public Task<ClubSport?> GetById(Guid Id) => _inner.GetById(Id);
        public Task<ClubSport?> GetById(int Id) => _inner.GetById(Id);
        public Task<IEnumerable<ClubSport>> GetSportFromClubId(Guid clubId) => _inner.GetSportFromClubId(clubId);
    }
}
