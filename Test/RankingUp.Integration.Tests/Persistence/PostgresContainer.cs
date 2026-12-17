using DotNet.Testcontainers.Builders;
using Npgsql;
using Testcontainers.PostgreSql;

namespace RankingUp.Integration.Tests.Persistence;

internal static class PostgresContainer
{
    /// <remarks>
    /// The image initializes on a temporary, socket-only server and then restarts: ready means a TCP connection
    /// from here succeeds.
    /// </remarks>
    public static PostgreSqlContainer Create() => new PostgreSqlBuilder("postgres:17-alpine")
        .WithWaitStrategy(Wait.ForUnixContainer().UntilDatabaseIsAvailable(
            NpgsqlFactory.Instance, wait => wait.WithTimeout(TimeSpan.FromMinutes(2))))
        .Build();
}
