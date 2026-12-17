using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace RankingUp.Integration.Tests.Journeys;

/// <summary>
/// The API as the imaginary web app sees it: the real <c>Program</c> hosted in memory against the test database
/// (plan "How done is checked").
/// </summary>
internal sealed class RankingUpApi(string connectionString) : WebApplicationFactory<Program>
{
    public const string SigningKey = "journeys-signing-key-with-at-least-32-bytes";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("DatabaseContext:ConnectionString", connectionString);
        builder.UseSetting("Jwt:SigningKey", SigningKey);
    }

    public static async Task<ApiResponse> PostAsync(HttpClient client, string route, object body)
        => await ApiResponse.ReadAsync(await client.PostAsJsonAsync(route, body));

    public static async Task<ApiResponse> GetAsync(HttpClient client, string route, string? accessToken = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, route);
        if (accessToken is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return await ApiResponse.ReadAsync(await client.SendAsync(request));
    }
}

/// <summary>A response and its <c>{ success, data }</c> or <c>{ success, errors }</c> envelope, when it has a body.</summary>
internal sealed record ApiResponse(HttpResponseMessage Message, JsonElement Body)
{
    public JsonElement Data => Body.GetProperty("data");

    public IReadOnlyList<string> Errors => [.. Body.GetProperty("errors").EnumerateArray().Select(error => error.GetString()!)];

    public static async Task<ApiResponse> ReadAsync(HttpResponseMessage message)
    {
        var content = await message.Content.ReadAsStringAsync();
        var body = string.IsNullOrEmpty(content) ? default : JsonDocument.Parse(content).RootElement.Clone();
        return new ApiResponse(message, body);
    }
}
