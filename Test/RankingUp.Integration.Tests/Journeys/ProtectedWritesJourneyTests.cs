using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using RankingUp.Infrastructure.Persistence.Migrations;
using RankingUp.Integration.Tests.Persistence;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.RegularExpressions;
using Testcontainers.PostgreSql;

namespace RankingUp.Integration.Tests.Journeys;

/// <summary>
/// Protected writes (R2, plan step 3.4c): every action needs sign-in and takes the user from the token, never from the
/// body; viewing stays public (product decisions: session viewing is public, live updates included).
/// </summary>
[TestClass]
public partial class ProtectedWritesJourneyTests
{
    private static readonly string[] AnonymousWrites = ["POST api/accounts", "POST api/tokens"];
    private static readonly string[] SignedInReads = ["GET api/me"];

    private static readonly PostgreSqlContainer Database = PostgresContainer.Create();
    private static RankingUpApi Api = null!;
    private static HttpClient Organizer = null!;

    [ClassInitialize]
    public static async Task StartApi(TestContext _)
    {
        await Database.StartAsync();
        DatabaseMigrator.Migrate(Database.GetConnectionString(), seed: true, NullLoggerFactory.Instance);
        Api = new RankingUpApi(Database.GetConnectionString());
        Organizer = await Api.CreateSignedInClientAsync("Olga", "olga@example.com");
    }

    [ClassCleanup]
    public static async Task StopApi()
    {
        Organizer.Dispose();
        await Api.DisposeAsync();
        await Database.DisposeAsync();
    }

    [TestMethod]
    public async Task R2_Joining_a_club_without_signing_in_asks_to_sign_in()
    {
        using var visitor = Api.CreateClient();
        var playerId = await NewPlayer("Paulo");

        // Screen "Riverside TT Club", not signed in → "Join club".
        var join = await RankingUpApi.PostAsync(visitor, $"/api/clubs/{RankingUpApi.DemoClub}/membership-requests", new { playerId });

        // Screen shows: "Sign in to continue".
        Assert.AreEqual(HttpStatusCode.Unauthorized, join.Message.StatusCode);
        CollectionAssert.AreEqual(new[] { "auth.sign_in_required" }, join.Errors.ToArray());
        Assert.AreEqual(0, await Scalar<int>(
            $"SELECT COUNT(*) FROM PlayerClubs JOIN Players ON Players.Id = PlayerClubs.PlayerId WHERE Players.UUId = '{playerId}'"));

        // Signed in, the same request goes through.
        var signedIn = await RankingUpApi.PostAsync(Organizer, $"/api/clubs/{RankingUpApi.DemoClub}/membership-requests", new { playerId });

        Assert.AreEqual(HttpStatusCode.Created, signedIn.Message.StatusCode);
        Assert.AreEqual(1, await Scalar<int>(
            $"SELECT COUNT(*) FROM PlayerClubs JOIN Players ON Players.Id = PlayerClubs.PlayerId WHERE Players.UUId = '{playerId}'"));
    }

    [TestMethod]
    public async Task R2_Joining_a_session_queue_without_signing_in_asks_to_sign_in()
    {
        using var visitor = Api.CreateClient();
        var sessionId = await NewSession();

        var join = await RankingUpApi.PostAsync(visitor, $"/api/sessions/{sessionId}/participants",
            new { playerId = RankingUpApi.DemoPlayerOne });

        Assert.AreEqual(HttpStatusCode.Unauthorized, join.Message.StatusCode);
        CollectionAssert.AreEqual(new[] { "auth.sign_in_required" }, join.Errors.ToArray());
        var participants = await RankingUpApi.GetAsync(visitor, $"/api/sessions/{sessionId}/participants");
        Assert.AreEqual(0, participants.Data.GetArrayLength());
    }

    [TestMethod]
    public async Task Every_write_without_a_token_answers_401_sign_in_required()
    {
        using var visitor = Api.CreateClient();
        var writes = ControllerEndpoints().Where(endpoint => endpoint.Method != HttpMethods.Get && !AnonymousWrites.Contains(endpoint.Name)).ToList();
        Assert.IsGreaterThanOrEqualTo(20, writes.Count, string.Join(", ", writes.Select(write => write.Name)));

        foreach (var write in writes)
        {
            var route = "/" + RouteParameter().Replace(write.Route, _ => Guid.NewGuid().ToString());
            var response = await RankingUpApi.SendAsync(visitor, new HttpMethod(write.Method), route, JsonContentOf(new { }));

            Assert.AreEqual(HttpStatusCode.Unauthorized, response.Message.StatusCode, write.Name);
            CollectionAssert.AreEqual(new[] { "auth.sign_in_required" }, response.Errors.ToArray(), write.Name);
        }
    }

    [TestMethod]
    public void Every_write_requires_sign_in_and_every_read_but_me_is_public()
    {
        foreach (var endpoint in ControllerEndpoints())
        {
            var anonymous = endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null;
            var expectAnonymous = endpoint.Method == HttpMethods.Get
                ? !SignedInReads.Contains(endpoint.Name)
                : AnonymousWrites.Contains(endpoint.Name);

            Assert.AreEqual(expectAnonymous, anonymous, $"{endpoint.Name}: public is {anonymous}, expected {expectAnonymous}.");
            Assert.IsNotEmpty(endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>(), endpoint.Name);
        }
    }

    [TestMethod]
    public async Task Viewing_clubs_players_sports_and_sessions_needs_no_sign_in()
    {
        using var visitor = Api.CreateClient();
        var sessionId = await NewSession();
        var sportId = (await RankingUpApi.GetAsync(visitor, "/api/sports")).Data[0].GetProperty("id").GetString();

        string[] reads =
        [
            "/api/sports", $"/api/sports/{sportId}", $"/api/sports/{sportId}/clubs",
            "/api/clubs", $"/api/clubs/{RankingUpApi.DemoClub}", $"/api/clubs/{RankingUpApi.DemoClub}/players",
            $"/api/clubs/{RankingUpApi.DemoClub}/sessions",
            "/api/players", $"/api/players/{RankingUpApi.DemoPlayerOne}",
            "/api/sessions", "/api/sessions/search?currentPage=1&itemsPerPage=10", $"/api/sessions/{sessionId}",
            $"/api/sessions/{sessionId}/participants", $"/api/sessions/{sessionId}/queue",
            $"/api/sessions/{sessionId}/matches", $"/api/sessions/{sessionId}/matches?isFinished=false",
            $"/api/sessions/{sessionId}/standings",
        ];
        foreach (var read in reads)
        {
            var response = await RankingUpApi.GetAsync(visitor, read);

            Assert.AreEqual(HttpStatusCode.OK, response.Message.StatusCode, read);
            Assert.IsTrue(response.Body.GetProperty("success").GetBoolean(), read);
        }
    }

    [TestMethod]
    public async Task The_user_comes_from_the_token_and_never_from_the_body()
    {
        var create = await RankingUpApi.PostAsync(Organizer, "/api/clubs", new
        {
            name = "Token Club",
            addressNumber = "10",
            address = "Rua Dois",
            state = "SP",
            country = "Brasil",
            postalCode = "01000-000",
            businessHourStart = "08:00",
            businessHourEnd = "22:00",
            userId = 999999,
        });

        Assert.AreEqual(HttpStatusCode.Created, create.Message.StatusCode);
        var clubId = create.Data.GetProperty("id").GetString();
        Assert.AreEqual($"/api/clubs/{clubId}", create.Message.Headers.Location?.OriginalString);
        Assert.IsFalse(create.Data.TryGetProperty("userId", out _), "The response must not carry the user id.");
        var olga = await Scalar<int>("SELECT Id FROM Users WHERE NormalizedEmail = 'OLGA@EXAMPLE.COM'");
        Assert.AreEqual(olga, await Scalar<int>($"SELECT CreatePersonId FROM Clubs WHERE UUId = '{clubId}'"));
    }

    [TestMethod]
    public async Task Players_created_or_edited_by_someone_else_do_not_become_their_account()
    {
        using var ana = await Api.CreateSignedInClientAsync("Ana", "ana@example.com");
        var anaPlayer = (await RankingUpApi.GetAsync(ana, "/api/me")).Data.GetProperty("player").GetProperty("id").GetString();
        var anaUser = await Scalar<int>("SELECT Id FROM Users WHERE NormalizedEmail = 'ANA@EXAMPLE.COM'");

        var created = await NewPlayer("Quick Player");
        var edit = await RankingUpApi.PutAsync(Organizer, $"/api/players/{anaPlayer}",
            new { name = "Ana Maria", description = "Plays on Fridays", phone = "11999990000" });

        Assert.AreEqual(HttpStatusCode.OK, edit.Message.StatusCode);
        Assert.AreEqual("Ana Maria", edit.Data.GetProperty("name").GetString());
        Assert.AreEqual(0, await Scalar<int>($"SELECT UserId FROM Players WHERE UUId = '{created}'"));
        Assert.AreEqual(anaUser, await Scalar<int>($"SELECT UserId FROM Players WHERE UUId = '{anaPlayer}'"));
        var me = await RankingUpApi.GetAsync(ana, "/api/me");
        Assert.AreEqual(anaPlayer, me.Data.GetProperty("player").GetProperty("id").GetString());
    }

    [TestMethod]
    public async Task A_valid_token_of_an_account_that_does_not_exist_is_refused()
    {
        using var client = Api.CreateClient();
        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = "rankingup-api",
            Audience = "rankingup-app",
            Claims = new Dictionary<string, object> { [JwtRegisteredClaimNames.Sub] = Guid.NewGuid().ToString() },
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(RankingUpApi.SigningKey)), SecurityAlgorithms.HmacSha256),
        });
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var create = await RankingUpApi.PostAsync(client, "/api/players", new { name = "Ghost", phone = "11900000000" });

        Assert.AreEqual(HttpStatusCode.Unauthorized, create.Message.StatusCode);
        CollectionAssert.AreEqual(new[] { "auth.sign_in_required" }, create.Errors.ToArray());
    }

    private static async Task<string> NewPlayer(string name)
    {
        var create = await RankingUpApi.PostAsync(Organizer, "/api/players",
            new { name, phone = $"119{Random.Shared.Next(10000000, 99999999)}" });
        Assert.AreEqual(HttpStatusCode.Created, create.Message.StatusCode);
        return create.Data.GetProperty("id").GetString()!;
    }

    private static async Task<string> NewSession()
    {
        var create = await RankingUpApi.PostAsync(Organizer, "/api/sessions", new
        {
            name = $"Protected {Guid.NewGuid():N}",
            description = "Protected writes journey",
            sameInformationClub = true,
            clubId = RankingUpApi.DemoClub,
            eventDate = "2026-12-20T18:00:00Z",
            eventHourStart = "18:00",
            eventHourEnd = "22:00",
            matchSameTime = 1,
        });
        Assert.AreEqual(HttpStatusCode.Created, create.Message.StatusCode);
        return create.Data.GetProperty("id").GetString()!;
    }

    private sealed record ControllerEndpoint(string Method, string Route, EndpointMetadataCollection Metadata)
    {
        public string Name => $"{Method} {Route}";
    }

    private static IEnumerable<ControllerEndpoint> ControllerEndpoints()
        => from endpoint in Api.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
           where endpoint.Metadata.GetMetadata<ControllerActionDescriptor>() is not null
           from method in endpoint.Metadata.GetRequiredMetadata<IHttpMethodMetadata>().HttpMethods
           select new ControllerEndpoint(method, endpoint.RoutePattern.RawText!, endpoint.Metadata);

    private static HttpContent JsonContentOf(object body)
        => new StringContent(JsonSerializer.Serialize(body), System.Text.Encoding.UTF8, "application/json");

    [GeneratedRegex(@"\{[^}]+\}")]
    private static partial Regex RouteParameter();

    private static async Task<T> Scalar<T>(string sql)
    {
        await using var connection = new NpgsqlConnection(Database.GetConnectionString());
        return (await connection.ExecuteScalarAsync<T>(sql))!;
    }
}
