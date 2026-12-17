using RankingUp.Infrastructure.Persistence.Migrations;

namespace RankingUp.Api.Setup;

/// <summary>
/// <c>migrate [--seed]</c>: applies the database migrations and exits instead of serving HTTP.
/// <c>--seed</c> also loads the local demo data and is refused outside the Development environment.
/// </summary>
public static class MigrateCommand
{
    public const string Name = "migrate";
    private const string SeedOption = "--seed";

    public static bool IsRequested(string[] args) => args is [Name, ..];

    /// <summary>Runs the command with the arguments after <c>migrate</c> and returns the process exit code.</summary>
    public static int Run(string[] options, string connectionString, IHostEnvironment environment, ILoggerFactory loggerFactory)
    {
        var logger = loggerFactory.CreateLogger(typeof(MigrateCommand));

        if (options is not ([] or [SeedOption]))
        {
            logger.LogError("Usage: migrate [{SeedOption}]", SeedOption);
            return 1;
        }

        var seed = options is [SeedOption];
        if (seed && !environment.IsDevelopment())
        {
            logger.LogError("{SeedOption} runs only in the Development environment, not in {Environment}.",
                SeedOption, environment.EnvironmentName);
            return 1;
        }

        var applied = DatabaseMigrator.Migrate(connectionString, seed, loggerFactory);
        logger.LogInformation("Database is up to date; {Count} script(s) applied.", applied.Count);
        return 0;
    }
}
