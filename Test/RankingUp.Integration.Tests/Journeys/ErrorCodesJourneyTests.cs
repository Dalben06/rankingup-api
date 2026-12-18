using Microsoft.Extensions.Logging.Abstractions;
using RankingUp.Infrastructure.Persistence.Migrations;
using RankingUp.Integration.Tests.Persistence;
using System.Net;
using System.Text;
using Testcontainers.PostgreSql;

namespace RankingUp.Integration.Tests.Journeys;

/// <summary>
/// Error codes (R2, plan step 3.4b): every way the API refuses a request answers with catalog codes in the error
/// envelope, never with text; the apps translate the codes. <see cref="ApiResponse"/> checks the envelope of each one.
/// Since step 3.4c this includes what the framework answers by itself: unknown route, wrong method, a body that is not JSON.
/// </summary>
[TestClass]
public class ErrorCodesJourneyTests
{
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
    public async Task R2_Sign_up_without_a_name_answers_its_shape_validation_code()
    {
        using var client = Api.CreateClient();

        var signUp = await RankingUpApi.PostAsync(client, "/api/accounts",
            new { name = "", email = "nameless@example.com", password = "a-secret" });

        Assert.AreEqual(HttpStatusCode.BadRequest, signUp.Message.StatusCode);
        CollectionAssert.AreEqual(new[] { "account.name_required" }, signUp.Errors.ToArray());
    }

    [TestMethod]
    public async Task R2_A_body_that_cannot_be_read_answers_request_field_invalid()
    {
        using var client = Api.CreateClient();
        using var body = new StringContent("""{ "name": "Ana", "email": "ana@example.com", "password": 12345678 }""",
            Encoding.UTF8, "application/json");

        var signUp = await RankingUpApi.SendAsync(client, HttpMethod.Post, "/api/accounts", body);

        Assert.AreEqual(HttpStatusCode.BadRequest, signUp.Message.StatusCode);
        Assert.IsTrue(signUp.Errors.All(code => code == "request.field_invalid"), string.Join(", ", signUp.Errors));
        StringAssert.Contains(signUp.Body.GetRawText(), "password");
    }

    [TestMethod]
    public async Task R2_Creating_a_club_without_its_required_fields_answers_one_code_per_field()
    {
        var create = await RankingUpApi.PostAsync(Organizer, "/api/clubs", new { });

        Assert.AreEqual(HttpStatusCode.BadRequest, create.Message.StatusCode);
        CollectionAssert.IsSubsetOf(
            new[] { "club.name_required", "club.address_required", "club.address_number_required", "club.state_required",
                "club.country_required", "club.postal_code_required" },
            create.Errors.ToArray());
    }

    [TestMethod]
    public async Task R2_A_rule_reported_as_a_notification_answers_its_code()
    {
        var update = await RankingUpApi.PutAsync(Organizer, $"/api/clubs/{Guid.NewGuid()}", new
        {
            name = "Nowhere Club",
            addressNumber = "1",
            address = "Rua Um",
            state = "SP",
            country = "Brasil",
            postalCode = "01000-000",
            businessHourStart = "08:00",
            businessHourEnd = "22:00",
        });

        Assert.AreEqual(HttpStatusCode.BadRequest, update.Message.StatusCode);
        CollectionAssert.AreEqual(new[] { "club.not_found" }, update.Errors.ToArray());
    }

    [TestMethod]
    public async Task R2_A_rule_raised_as_an_exception_answers_its_code()
    {
        var disable = await RankingUpApi.SendAsync(Organizer, HttpMethod.Delete, $"/api/clubs/{Guid.NewGuid()}");

        Assert.AreEqual(HttpStatusCode.BadRequest, disable.Message.StatusCode);
        CollectionAssert.AreEqual(new[] { "club.not_found" }, disable.Errors.ToArray());
    }

    [TestMethod]
    [DataRow("/api/nowhere")]
    [DataRow("/api/Club/GetAll")]
    [DataRow("/api/clubs/not-a-guid")]
    public async Task An_unknown_route_answers_404_request_route_not_found(string route)
    {
        using var client = Api.CreateClient();

        var response = await RankingUpApi.GetAsync(client, route);

        Assert.AreEqual(HttpStatusCode.NotFound, response.Message.StatusCode);
        CollectionAssert.AreEqual(new[] { "request.route_not_found" }, response.Errors.ToArray());
    }

    [TestMethod]
    public async Task A_route_called_with_the_wrong_method_answers_405_request_method_not_allowed()
    {
        using var client = Api.CreateClient();

        var response = await RankingUpApi.SendAsync(client, HttpMethod.Delete, "/api/sports");

        Assert.AreEqual(HttpStatusCode.MethodNotAllowed, response.Message.StatusCode);
        CollectionAssert.AreEqual(new[] { "request.method_not_allowed" }, response.Errors.ToArray());
    }

    [TestMethod]
    public async Task A_body_that_is_not_json_answers_415_request_unsupported_media_type()
    {
        using var client = Api.CreateClient();
        using var body = new StringContent("name=Ana&email=ana@example.com", Encoding.UTF8, "application/x-www-form-urlencoded");

        var signUp = await RankingUpApi.SendAsync(client, HttpMethod.Post, "/api/accounts", body);

        Assert.AreEqual(HttpStatusCode.UnsupportedMediaType, signUp.Message.StatusCode);
        CollectionAssert.AreEqual(new[] { "request.unsupported_media_type" }, signUp.Errors.ToArray());
    }

    [TestMethod]
    public async Task A_signed_in_write_with_a_body_that_is_not_json_answers_415_too()
    {
        using var body = new StringContent("{}", Encoding.UTF8, "text/plain");

        var create = await RankingUpApi.SendAsync(Organizer, HttpMethod.Post, "/api/clubs", body);

        Assert.AreEqual(HttpStatusCode.UnsupportedMediaType, create.Message.StatusCode);
        CollectionAssert.AreEqual(new[] { "request.unsupported_media_type" }, create.Errors.ToArray());
    }
}
