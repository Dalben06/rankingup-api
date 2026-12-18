using Microsoft.Extensions.Logging.Abstractions;
using RankingUp.Infrastructure.Persistence.Migrations;
using RankingUp.Integration.Tests.Persistence;
using System.Net;
using System.Text.Json;
using Testcontainers.PostgreSql;

namespace RankingUp.Integration.Tests.Journeys;

/// <summary>
/// Journey "Ranking session" (plan step 3.4c): what <c>Scripts/smoke_local.sh</c> checked until this step, through the
/// REST routes and signed in. The seeded reference data is there, and an organizer creates a session, starts it, adds
/// two players, calls the match from the queue, enters the result and finishes the session; the result, the standings
/// and the search show it. The session rules of the spec (R18–R26) are checked from step 5.4 on.
/// </summary>
[TestClass]
public class SessionJourneyTests
{
    private static readonly PostgreSqlContainer Database = PostgresContainer.Create();
    private static RankingUpApi Api = null!;

    [ClassInitialize]
    public static async Task StartApi(TestContext _)
    {
        await Database.StartAsync();
        DatabaseMigrator.Migrate(Database.GetConnectionString(), seed: true, NullLoggerFactory.Instance);
        Api = new RankingUpApi(Database.GetConnectionString());
    }

    [ClassCleanup]
    public static async Task StopApi()
    {
        await Api.DisposeAsync();
        await Database.DisposeAsync();
    }

    [TestMethod]
    public async Task The_api_is_ready_with_the_seeded_reference_data()
    {
        using var visitor = Api.CreateClient();

        var ready = await visitor.GetAsync("/health/ready");
        var sports = await RankingUpApi.GetAsync(visitor, "/api/sports");
        var clubs = await RankingUpApi.GetAsync(visitor, "/api/clubs");
        var players = await RankingUpApi.GetAsync(visitor, "/api/players");

        Assert.AreEqual(HttpStatusCode.OK, ready.StatusCode);
        Assert.AreEqual(1, sports.Data.GetArrayLength());
        Assert.AreEqual("Table tennis", sports.Data[0].GetProperty("name").GetString());
        Assert.IsGreaterThanOrEqualTo(1, clubs.Data.GetArrayLength());
        Assert.IsGreaterThanOrEqualTo(2, players.Data.GetArrayLength());
    }

    [TestMethod]
    public async Task A_ranking_session_runs_from_creation_to_its_finished_result()
    {
        using var organizer = await Api.CreateSignedInClientAsync("Olga", "olga@example.com");
        using var visitor = Api.CreateClient();

        // Create the session at the demo club, then start it.
        var create = await RankingUpApi.PostAsync(organizer, "/api/sessions", new
        {
            name = "Friday ranking",
            description = "Session journey",
            sameInformationClub = true,
            clubId = RankingUpApi.DemoClub,
            eventDate = "2026-11-20T18:00:00Z",
            eventHourStart = "18:00",
            eventHourEnd = "22:00",
            onlyClubMembers = true,
            price = 20,
            memberPrice = 10,
            matchSameTime = 1,
            latitude = -23.5505,
            longitude = -46.6333,
            autoQueue = false,
            hasNotificationToPlayer = true,
        });
        Assert.AreEqual(HttpStatusCode.Created, create.Message.StatusCode);
        var sessionId = create.Data.GetProperty("id").GetString()!;
        Assert.AreEqual($"/api/sessions/{sessionId}", create.Message.Headers.Location?.OriginalString);
        Assert.AreEqual(RankingUpApi.DemoClub, create.Data.GetProperty("clubId").GetString());

        Assert.AreEqual(HttpStatusCode.NoContent, (await RankingUpApi.PostAsync(organizer, $"/api/sessions/{sessionId}/start")).Message.StatusCode);

        // Two club members join: both wait in the queue, which anyone can watch.
        foreach (var playerId in new[] { RankingUpApi.DemoPlayerOne, RankingUpApi.DemoPlayerTwo })
        {
            var join = await RankingUpApi.PostAsync(organizer, $"/api/sessions/{sessionId}/participants", new { playerId });
            Assert.AreEqual(HttpStatusCode.Created, join.Message.StatusCode);
            Assert.AreEqual(sessionId, join.Data.GetProperty("sessionId").GetString());
            Assert.AreEqual(playerId, join.Data.GetProperty("playerId").GetString());
        }
        Assert.AreEqual(2, (await RankingUpApi.GetAsync(visitor, $"/api/sessions/{sessionId}/queue")).Data.GetArrayLength());

        // Call the match from the queue: it is being played and the queue is empty.
        var match = await RankingUpApi.PostAsync(organizer, $"/api/sessions/{sessionId}/matches/from-queue");
        Assert.AreEqual(HttpStatusCode.Created, match.Message.StatusCode);
        var matchId = match.Data.GetProperty("id").GetString()!;
        Assert.AreEqual(1, (await RankingUpApi.GetAsync(visitor, $"/api/sessions/{sessionId}/matches?isFinished=false")).Data.GetArrayLength());
        Assert.AreEqual(0, (await RankingUpApi.GetAsync(visitor, $"/api/sessions/{sessionId}/queue")).Data.GetArrayLength());

        // Enter the result 11–5, then finish the session.
        var result = await RankingUpApi.PutAsync(organizer, $"/api/matches/{matchId}",
            new { teamOneGamePoints = 11, teamTwoGamePoints = 5, isFinished = true });
        Assert.AreEqual(HttpStatusCode.OK, result.Message.StatusCode);
        Assert.AreEqual(matchId, result.Data.GetProperty("id").GetString());

        Assert.AreEqual(HttpStatusCode.NoContent, (await RankingUpApi.PostAsync(organizer, $"/api/sessions/{sessionId}/finish")).Message.StatusCode);

        // Anyone sees the finished session, its result, the standings and finds it in the search.
        var session = await RankingUpApi.GetAsync(visitor, $"/api/sessions/{sessionId}");
        Assert.IsTrue(session.Data.GetProperty("isFinish").GetBoolean());
        Assert.AreEqual("11 - 5", session.Data.GetProperty("games")[0].GetProperty("titleGamePoints").GetString());

        var standings = await RankingUpApi.GetAsync(visitor, $"/api/sessions/{sessionId}/standings");
        Assert.AreEqual(1, standings.Data.EnumerateArray().Count(row => row.GetProperty("wins").GetInt32() == 1));

        var search = await RankingUpApi.GetAsync(visitor, "/api/sessions/search?isRanking=true&onlyFinished=true&currentPage=1&itemsPerPage=100");
        Assert.AreEqual(100, search.Data.GetProperty("itemsPerPage").GetInt32());
        Assert.IsTrue(search.Data.GetProperty("totalItems").GetInt32() >= 1);
        Assert.IsTrue(search.Data.GetProperty("datasource").EnumerateArray()
            .Any(item => item.GetProperty("id").GetString() == sessionId), search.Body.GetRawText());
    }

    [TestMethod]
    public async Task A_participant_is_removed_only_through_their_own_session()
    {
        using var organizer = await Api.CreateSignedInClientAsync("Rui", "rui@example.com");
        var first = await NewSession(organizer);
        var second = await NewSession(organizer);
        var join = await RankingUpApi.PostAsync(organizer, $"/api/sessions/{first}/participants",
            new { playerId = RankingUpApi.DemoPlayerOne });
        var participantId = join.Data.GetProperty("id").GetString();

        var wrongSession = await RankingUpApi.SendAsync(organizer, HttpMethod.Delete, $"/api/sessions/{second}/participants/{participantId}");
        var ownSession = await RankingUpApi.SendAsync(organizer, HttpMethod.Delete, $"/api/sessions/{first}/participants/{participantId}");

        Assert.AreEqual(HttpStatusCode.BadRequest, wrongSession.Message.StatusCode);
        CollectionAssert.AreEqual(new[] { "session.participant_not_found" }, wrongSession.Errors.ToArray());
        Assert.AreEqual(HttpStatusCode.NoContent, ownSession.Message.StatusCode);
        Assert.AreEqual(0, (await RankingUpApi.GetAsync(organizer, $"/api/sessions/{first}/participants")).Data.GetArrayLength());
    }

    private static async Task<string> NewSession(HttpClient organizer)
    {
        var create = await RankingUpApi.PostAsync(organizer, "/api/sessions", new
        {
            name = $"Session {Guid.NewGuid():N}",
            description = "Session journey",
            sameInformationClub = true,
            clubId = RankingUpApi.DemoClub,
            eventDate = "2026-11-20T18:00:00Z",
            eventHourStart = "18:00",
            eventHourEnd = "22:00",
            matchSameTime = 1,
        });
        Assert.AreEqual(HttpStatusCode.Created, create.Message.StatusCode, create.Body.ValueKind == JsonValueKind.Undefined ? "" : create.Body.GetRawText());
        return create.Data.GetProperty("id").GetString()!;
    }
}
