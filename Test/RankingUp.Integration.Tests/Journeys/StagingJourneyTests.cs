using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using RankingUp.Api.Setup;
using RankingUp.Infrastructure.Persistence.Migrations;
using RankingUp.Integration.Tests.Persistence;
using System.Net;
using System.Text.RegularExpressions;
using Testcontainers.PostgreSql;

namespace RankingUp.Integration.Tests.Journeys;

/// <summary>
/// The API as staging runs it (plan step 4.1a): the <c>Staging</c> environment with an empty database, behind a
/// reverse proxy that sends the client's IP in a header, with the per-IP limits on sign-up and sign-in.
/// </summary>
[TestClass]
public partial class StagingJourneyTests
{
    private const string ClientIpHeader = "X-Client-Ip";

    private static readonly PostgreSqlContainer Database = PostgresContainer.Create();
    private static RankingUpApi Api = null!;

    [ClassInitialize]
    public static async Task StartApi(TestContext _)
    {
        await Database.StartAsync();
        DatabaseMigrator.Migrate(Database.GetConnectionString(), seed: false, NullLoggerFactory.Instance);
        Api = new RankingUpApi(Database.GetConnectionString(), "Staging", builder =>
        {
            builder.UseSetting("RateLimits:SignUpsPerHour", "1");
            builder.UseSetting("RateLimits:SignInsPerMinute", "2");
            builder.UseSetting("ReverseProxy:ClientIpHeader", ClientIpHeader);
            builder.UseSetting("ReverseProxy:TrustedNetworks:0", "10.0.0.0/8");
            builder.ConfigureServices(services => services.AddSingleton<IStartupFilter, FromTheProxy>());
        });
    }

    [ClassCleanup]
    public static async Task StopApi()
    {
        await Api.DisposeAsync();
        await Database.DisposeAsync();
    }

    [TestMethod]
    public async Task Ready_reports_the_commit_the_api_was_built_from()
    {
        using var client = Api.CreateClient();

        var ready = await RankingUpApi.GetAsync(client, "/health/ready");

        Assert.AreEqual(HttpStatusCode.OK, ready.Message.StatusCode);
        Assert.AreEqual("Healthy", ready.Body.GetProperty("status").GetString());
        Assert.AreEqual(HealthConfig.Commit, ready.Body.GetProperty("commit").GetString());
        Assert.MatchesRegex(CommitHash(), HealthConfig.Commit);
    }

    [TestMethod]
    public async Task Swagger_stays_on_in_staging()
    {
        using var client = Api.CreateClient();

        using var document = await client.GetAsync("/swagger/v1/swagger.json");

        Assert.AreEqual(HttpStatusCode.OK, document.StatusCode);
    }

    [TestMethod]
    public async Task Sign_in_over_the_limit_answers_429_for_that_client_ip_only()
    {
        using var client = ClientAt("203.0.113.10");
        var signIn = new { email = "nobody@example.com", password = "wrong-secret" };

        for (var attempt = 1; attempt <= 2; attempt++)
        {
            var allowed = await RankingUpApi.PostAsync(client, "/api/tokens", signIn);
            Assert.AreEqual(HttpStatusCode.BadRequest, allowed.Message.StatusCode, $"Attempt {attempt}");
        }
        var limited = await RankingUpApi.PostAsync(client, "/api/tokens", signIn);
        using var otherClient = ClientAt("203.0.113.11");
        var otherIp = await RankingUpApi.PostAsync(otherClient, "/api/tokens", signIn);

        Assert.AreEqual(HttpStatusCode.TooManyRequests, limited.Message.StatusCode);
        CollectionAssert.AreEqual(new[] { "request.too_many_requests" }, limited.Errors.ToArray());
        Assert.AreEqual(HttpStatusCode.BadRequest, otherIp.Message.StatusCode);
    }

    [TestMethod]
    public async Task Sign_up_over_the_limit_answers_429()
    {
        using var client = ClientAt("203.0.113.20");

        var first = await RankingUpApi.PostAsync(client, "/api/accounts",
            new { name = "Ana", email = "ana@example.com", password = "ana-secret" });
        var second = await RankingUpApi.PostAsync(client, "/api/accounts",
            new { name = "Bia", email = "bia@example.com", password = "bia-secret" });

        Assert.AreEqual(HttpStatusCode.Created, first.Message.StatusCode);
        Assert.AreEqual(HttpStatusCode.TooManyRequests, second.Message.StatusCode);
        CollectionAssert.AreEqual(new[] { "request.too_many_requests" }, second.Errors.ToArray());
    }

    /// <summary>A client whose requests come through the proxy on behalf of <paramref name="clientIp"/>.</summary>
    private static HttpClient ClientAt(string clientIp)
    {
        var client = Api.CreateClient();
        client.DefaultRequestHeaders.Add(ClientIpHeader, clientIp);
        return client;
    }

    [GeneratedRegex("^[0-9a-f]{40}$")]
    private static partial Regex CommitHash();

    /// <summary>The in-memory server has no connection IP: every request arrives from the proxy's trusted network.</summary>
    private sealed class FromTheProxy : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((HttpContext context, RequestDelegate nextMiddleware) =>
            {
                context.Connection.RemoteIpAddress = IPAddress.Parse("10.0.0.2");
                return nextMiddleware(context);
            });
            next(app);
        };
    }
}
