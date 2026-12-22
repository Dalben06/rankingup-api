using RankingUp.Integration.Tests.Journeys;
using System.Text.Json;

namespace RankingUp.Integration.Tests.Setup;

/// <summary>The OpenAPI document the web app generates its types from: every response declares its body.</summary>
[TestClass]
public class OpenApiDocumentTests
{
    private static JsonElement Document;

    [ClassInitialize]
    public static async Task ReadDocument(TestContext _)
    {
        // Generating the document never opens a database connection.
        await using var api = new RankingUpApi("Host=unused");
        using var client = api.CreateClient();
        Document = JsonDocument.Parse(await client.GetStringAsync("/swagger/v1/swagger.json")).RootElement.Clone();
    }

    [TestMethod]
    public void Every_operation_declares_its_success_body_and_its_errors()
    {
        var operations = Document.GetProperty("paths").EnumerateObject()
            .SelectMany(path => path.Value.EnumerateObject().Select(operation => (Name: $"{operation.Name} {path.Name}", operation.Value)))
            .ToList();
        Assert.IsGreaterThanOrEqualTo(40, operations.Count);

        foreach (var (name, operation) in operations)
        {
            var responses = operation.GetProperty("responses");
            var success = responses.EnumerateObject().Single(response => response.Name.StartsWith('2'));
            if (success.Name == "204")
                Assert.IsFalse(success.Value.TryGetProperty("content", out _), name);
            else
                Assert.MatchesRegex("(Data|List)Response$", SchemaOf(success.Value), name);

            string[] errors = operation.TryGetProperty("security", out _) ? ["400", "401", "500"] : ["400", "500"];
            foreach (var status in errors)
                Assert.EndsWith("/ErrorEnvelope", SchemaOf(responses.GetProperty(status)), $"{name} {status}");
        }
    }

    [TestMethod]
    public void Sports_are_a_list_of_sports()
    {
        var response = Document.GetProperty("paths").GetProperty("/api/sports").GetProperty("get")
            .GetProperty("responses").GetProperty("200");
        Assert.AreEqual("#/components/schemas/SportViewModelListResponse", SchemaOf(response));

        var list = Schema("SportViewModelListResponse");
        CollectionAssert.AreEquivalent(new[] { "success", "data" },
            list.GetProperty("required").EnumerateArray().Select(property => property.GetString()).ToArray());
        var data = list.GetProperty("properties").GetProperty("data");
        Assert.AreEqual("#/components/schemas/SportViewModel", data.GetProperty("items").GetProperty("$ref").GetString());
        Assert.IsFalse(IsNullable(data));
        CollectionAssert.AreEquivalent(new[] { "id", "name", "description" },
            Schema("SportViewModel").GetProperty("properties").EnumerateObject().Select(property => property.Name).ToArray());
    }

    [TestMethod]
    public void What_can_be_null_is_nullable()
    {
        // GET /api/sports/{id} answers `data: null` for an unknown id.
        Assert.IsTrue(IsNullable(Schema("SportViewModelDataResponse").GetProperty("properties").GetProperty("data")));

        // The player of a new account has no phone, although the field is required when a player is updated.
        var player = Schema("PlayerViewModel").GetProperty("properties");
        Assert.IsTrue(IsNullable(player.GetProperty("phone")));
        Assert.IsFalse(IsNullable(player.GetProperty("id")));
    }

    private static JsonElement Schema(string name)
        => Document.GetProperty("components").GetProperty("schemas").GetProperty(name);

    private static string SchemaOf(JsonElement response)
        => response.GetProperty("content").GetProperty("application/json").GetProperty("schema").GetProperty("$ref").GetString()!;

    private static bool IsNullable(JsonElement schema)
        => schema.TryGetProperty("nullable", out var nullable) && nullable.GetBoolean();
}
