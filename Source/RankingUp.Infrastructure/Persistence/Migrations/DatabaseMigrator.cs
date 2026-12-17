using DbUp;
using Microsoft.Extensions.Logging;

namespace RankingUp.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Applies the numbered SQL scripts embedded in this assembly with DbUp (tech plan decision 9).
    /// Every applied script is recorded in the <c>schemaversions</c> table and never runs again.
    /// </summary>
    public static class DatabaseMigrator
    {
        private const string SchemaFolder = ".Persistence.Migrations.Scripts.";
        private const string SeedFolder = ".Persistence.Migrations.Seed.";

        /// <summary>Applies the pending schema scripts and, when <paramref name="seed"/> is set, the pending seed scripts.</summary>
        /// <returns>The names of the scripts applied by this run, in order.</returns>
        public static IReadOnlyList<string> Migrate(string connectionString, bool seed, ILoggerFactory loggerFactory)
        {
            var applied = Apply(connectionString, SchemaFolder, loggerFactory);

            if (seed)
                applied = [.. applied, .. Apply(connectionString, SeedFolder, loggerFactory)];

            return applied;
        }

        private static IReadOnlyList<string> Apply(string connectionString, string folder, ILoggerFactory loggerFactory)
        {
            var result = DeployChanges.To
                .PostgresqlDatabase(connectionString)
                .WithScriptsEmbeddedInAssembly(typeof(DatabaseMigrator).Assembly, name => name.Contains(folder, StringComparison.Ordinal))
                .WithTransactionPerScript()
                .LogTo(loggerFactory)
                .Build()
                .PerformUpgrade();

            if (!result.Successful)
                throw new InvalidOperationException($"Migration failed at script '{result.ErrorScript?.Name}'.", result.Error);

            return [.. result.Scripts.Select(script => script.Name)];
        }
    }
}
