using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using RankingUp.Api.Errors;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace RankingUp.Integration.Tests.Journeys;

/// <summary>
/// The API as the imaginary web app sees it: the real <c>Program</c> hosted in memory against the test database
/// (plan "How done is checked").
/// </summary>
internal sealed class RankingUpApi(string connectionString, string environment = "Development",
    Action<IWebHostBuilder>? configure = null) : WebApplicationFactory<Program>
{
    public const string SigningKey = "journeys-signing-key-with-at-least-32-bytes";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(environment);
        builder.UseSetting("DatabaseContext:ConnectionString", connectionString);
        builder.UseSetting("Jwt:SigningKey", SigningKey);
        // The journeys sign up and sign in many people from one test client: the per-IP limits stay out of their way.
        builder.UseSetting("RateLimits:SignUpsPerHour", "1000");
        builder.UseSetting("RateLimits:SignInsPerMinute", "1000");
        configure?.Invoke(builder);
    }

    public const string DemoClub = "11111111-1111-4111-8111-111111111111";
    public const string DemoPlayerOne = "22222222-2222-4222-8222-222222222221";
    public const string DemoPlayerTwo = "22222222-2222-4222-8222-222222222222";

    /// <summary>A client of a person who signed up and signed in: every request carries their access token.</summary>
    public async Task<HttpClient> CreateSignedInClientAsync(string name, string email)
    {
        const string password = "journey-secret";
        var client = CreateClient();
        var signUp = await PostAsync(client, "/api/accounts", new { name, email, password });
        Assert.AreEqual(HttpStatusCode.Created, signUp.Message.StatusCode, $"Sign up {email}");
        var signIn = await PostAsync(client, "/api/tokens", new { email, password });
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", signIn.Data.GetProperty("accessToken").GetString());
        return client;
    }

    public static async Task<ApiResponse> PostAsync(HttpClient client, string route, object? body = null)
        => await ApiResponse.ReadAsync(await client.PostAsJsonAsync(route, body ?? new { }));

    public static async Task<ApiResponse> PutAsync(HttpClient client, string route, object body)
        => await ApiResponse.ReadAsync(await client.PutAsJsonAsync(route, body));

    public static async Task<ApiResponse> SendAsync(HttpClient client, HttpMethod method, string route, HttpContent? content = null)
    {
        using var request = new HttpRequestMessage(method, route) { Content = content };
        return await ApiResponse.ReadAsync(await client.SendAsync(request));
    }

    public static async Task<ApiResponse> GetAsync(HttpClient client, string route, string? accessToken = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, route);
        if (accessToken is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return await ApiResponse.ReadAsync(await client.SendAsync(request));
    }
}

/// <summary>
/// A response and its <c>{ success, data }</c> or <c>{ success, errors }</c> envelope, when it has a body. Every error
/// response read here is checked (plan step 3.4b): the envelope with at least one error, each error only a catalog
/// <c>code</c> and its <c>args</c>, and no text.
/// </summary>
internal sealed record ApiResponse(HttpResponseMessage Message, JsonElement Body)
{
    public JsonElement Data => Body.GetProperty("data");

    /// <summary>The codes of the errors, in order.</summary>
    public IReadOnlyList<string> Errors => [.. Body.GetProperty("errors").EnumerateArray().Select(error => error.GetProperty("code").GetString()!)];

    /// <summary>The <c>args</c> of the only error.</summary>
    public JsonElement ErrorArgs => Body.GetProperty("errors").EnumerateArray().Single().GetProperty("args");

    public static async Task<ApiResponse> ReadAsync(HttpResponseMessage message)
    {
        var content = await message.Content.ReadAsStringAsync();
        var body = string.IsNullOrEmpty(content) ? default : JsonDocument.Parse(content).RootElement.Clone();
        if (!message.IsSuccessStatusCode)
            AssertErrorEnvelope(message, content, body);
        return new ApiResponse(message, body);
    }

    private static void AssertErrorEnvelope(HttpResponseMessage message, string content, JsonElement body)
    {
        var request = $"{message.RequestMessage?.Method} {message.RequestMessage?.RequestUri?.AbsolutePath} → {(int)message.StatusCode}";
        Assert.AreEqual(JsonValueKind.Object, body.ValueKind, $"{request} has no error envelope: '{content}'.");
        CollectionAssert.AreEquivalent(new[] { "success", "errors" }, body.EnumerateObject().Select(property => property.Name).ToArray(), request);
        Assert.IsFalse(body.GetProperty("success").GetBoolean(), request);

        var errors = body.GetProperty("errors").EnumerateArray().ToList();
        Assert.IsNotEmpty(errors, $"{request} has no errors.");
        foreach (var error in errors)
        {
            CollectionAssert.AreEquivalent(new[] { "code", "args" }, error.EnumerateObject().Select(property => property.Name).ToArray(), request);
            var code = error.GetProperty("code").GetString()!;
            Assert.IsTrue(ErrorCatalog.Contains(code), $"{request} sent '{code}', which is not in an error catalog.");
            Assert.AreEqual(JsonValueKind.Object, error.GetProperty("args").ValueKind, request);
        }
        Assert.IsFalse(content.Any(character => character > 127), $"{request} sent text: '{content}'.");
    }
}
