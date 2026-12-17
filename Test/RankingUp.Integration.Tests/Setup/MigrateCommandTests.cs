using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using RankingUp.Api.Setup;

namespace RankingUp.Integration.Tests.Setup;

/// <summary>The checks `migrate` makes before it touches the database (no database needed).</summary>
[TestClass]
public class MigrateCommandTests
{
    // Nothing listens here: a run that got past the checks would fail to connect instead of returning 1.
    private const string UnreachableDatabase = "Host=127.0.0.1;Port=1;Database=none;Username=none;Password=none;Timeout=1";

    [TestMethod]
    [DataRow("Production")]
    [DataRow("Staging")]
    public void Seed_is_refused_outside_development(string environmentName)
    {
        var exitCode = MigrateCommand.Run(["--seed"], UnreachableDatabase, new Environment(environmentName), NullLoggerFactory.Instance);

        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    public void Unknown_option_is_refused()
    {
        var exitCode = MigrateCommand.Run(["--drop"], UnreachableDatabase, new Environment(Environments.Development), NullLoggerFactory.Instance);

        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    [DataRow(new[] { "migrate" }, true)]
    [DataRow(new[] { "migrate", "--seed" }, true)]
    [DataRow(new string[0], false)]
    [DataRow(new[] { "--urls", "http://+:8080" }, false)]
    public void Migrate_is_requested_by_the_first_argument(string[] args, bool expected) =>
        Assert.AreEqual(expected, MigrateCommand.IsRequested(args));

    private sealed class Environment(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;
        public string ApplicationName { get; set; } = "RankingUp.Api";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
