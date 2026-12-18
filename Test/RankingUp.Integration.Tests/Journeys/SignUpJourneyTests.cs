using Dapper;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using RankingUp.Infrastructure.Persistence.Migrations;
using RankingUp.Integration.Tests.Persistence;
using System.Net;
using System.Text.Json;
using Testcontainers.PostgreSql;

namespace RankingUp.Integration.Tests.Journeys;

/// <summary>
/// Journey "Sign up" (R2, plan step 3.4a): a person signs up, signs in and sees their single player profile; repeated
/// wrong passwords block sign-in for a while.
/// </summary>
[TestClass]
public class SignUpJourneyTests
{
    private static readonly PostgreSqlContainer Database = PostgresContainer.Create();
    private static RankingUpApi Api = null!;

    [ClassInitialize]
    public static async Task StartApi(TestContext _)
    {
        await Database.StartAsync();
        DatabaseMigrator.Migrate(Database.GetConnectionString(), seed: false, NullLoggerFactory.Instance);
        Api = new RankingUpApi(Database.GetConnectionString());
    }

    [ClassCleanup]
    public static async Task StopApi()
    {
        await Api.DisposeAsync();
        await Database.DisposeAsync();
    }

    [TestMethod]
    public async Task R2_SignUp_gives_an_account_and_its_player_profile_together()
    {
        using var client = Api.CreateClient();

        // Screen "Sign up": name Ana, email ana@example.com, a password → "Create account".
        var signUp = await RankingUpApi.PostAsync(client, "/api/accounts",
            new { name = "Ana", email = "ana@example.com", password = "ana-secret" });

        // Screen shows: Ana's player profile.
        Assert.AreEqual(HttpStatusCode.Created, signUp.Message.StatusCode);
        Assert.AreEqual("/api/me", signUp.Message.Headers.Location?.OriginalString);
        Assert.AreEqual("ana@example.com", signUp.Data.GetProperty("email").GetString());
        Assert.AreEqual("Ana", signUp.Data.GetProperty("player").GetProperty("name").GetString());

        // Screen "Sign in" with the same email and password.
        var signIn = await RankingUpApi.PostAsync(client, "/api/tokens",
            new { email = "ana@example.com", password = "ana-secret" });

        // The app keeps a JWT that expires in 7 days.
        Assert.AreEqual(HttpStatusCode.OK, signIn.Message.StatusCode);
        var accessToken = signIn.Data.GetProperty("accessToken").GetString()!;
        var token = new JsonWebToken(accessToken);
        Assert.AreEqual(TimeSpan.FromDays(7), token.ValidTo - token.IssuedAt);
        Assert.AreEqual(token.ValidTo, signIn.Data.GetProperty("expiresAt").GetDateTimeOffset().UtcDateTime);
        Assert.AreEqual(SecurityAlgorithms.HmacSha256, token.Alg);
        Assert.AreEqual("rankingup-api", token.Issuer);
        CollectionAssert.AreEqual(new[] { "rankingup-app" }, token.Audiences.ToArray());

        // Screen "My profile" with the token: Ana's profile, one player, no way to add a second one.
        var me = await RankingUpApi.GetAsync(client, "/api/me", accessToken);

        Assert.AreEqual(HttpStatusCode.OK, me.Message.StatusCode);
        Assert.AreEqual(signUp.Data.GetProperty("id").GetString(), token.Subject);
        Assert.AreEqual(token.Subject, me.Data.GetProperty("id").GetString());
        Assert.AreEqual(JsonValueKind.Object, me.Data.GetProperty("player").ValueKind);
        Assert.AreEqual(signUp.Data.GetProperty("player").GetProperty("id").GetString(),
            me.Data.GetProperty("player").GetProperty("id").GetString());
        Assert.AreEqual("Ana", me.Data.GetProperty("player").GetProperty("name").GetString());
        Assert.AreEqual(1, await Scalar<int>(
            "SELECT COUNT(*) FROM Players JOIN Users ON Users.PlayerId = Players.Id WHERE Users.NormalizedEmail = 'ANA@EXAMPLE.COM'"));
        Assert.AreEqual(await Scalar<int>("SELECT Id FROM Users WHERE NormalizedEmail = 'ANA@EXAMPLE.COM'"),
            await Scalar<int>($"SELECT UserId FROM Players WHERE UUId = '{me.Data.GetProperty("player").GetProperty("id").GetString()}'"));
    }

    [TestMethod]
    public async Task R2_Me_without_a_token_is_refused()
    {
        using var client = Api.CreateClient();

        var me = await RankingUpApi.GetAsync(client, "/api/me");

        Assert.AreEqual(HttpStatusCode.Unauthorized, me.Message.StatusCode);
        CollectionAssert.AreEqual(new[] { "auth.sign_in_required" }, me.Errors.ToArray());
    }

    [TestMethod]
    public async Task R2_Me_with_a_token_signed_by_another_key_is_refused()
    {
        using var client = Api.CreateClient();
        var forged = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = "rankingup-api",
            Audience = "rankingup-app",
            Claims = new Dictionary<string, object> { [JwtRegisteredClaimNames.Sub] = Guid.NewGuid().ToString() },
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey("another-signing-key-with-at-least-32-bytes"u8.ToArray()), SecurityAlgorithms.HmacSha256),
        });

        var me = await RankingUpApi.GetAsync(client, "/api/me", forged);

        Assert.AreEqual(HttpStatusCode.Unauthorized, me.Message.StatusCode);
        CollectionAssert.AreEqual(new[] { "auth.sign_in_required" }, me.Errors.ToArray());
    }

    [TestMethod]
    public async Task R2_Five_wrong_passwords_in_a_row_block_sign_in_until_the_lockout_ends()
    {
        using var client = Api.CreateClient();
        await SignUp(client, "Carla", "carla@example.com", "carla-secret");

        for (var attempt = 1; attempt <= 4; attempt++)
        {
            var wrong = await SignIn(client, "carla@example.com", "wrong-password");
            Assert.AreEqual(HttpStatusCode.BadRequest, wrong.Message.StatusCode);
            CollectionAssert.AreEqual(new[] { "auth.invalid_credentials" }, wrong.Errors.ToArray());
        }
        var fifth = await SignIn(client, "carla@example.com", "wrong-password");
        var right = await SignIn(client, "carla@example.com", "carla-secret");

        // Screen shows: "Too many attempts — try again later" (auth.locked_out), even with the right password.
        CollectionAssert.AreEqual(new[] { "auth.locked_out" }, fifth.Errors.ToArray());
        Assert.AreEqual(HttpStatusCode.BadRequest, right.Message.StatusCode);
        CollectionAssert.AreEqual(new[] { "auth.locked_out" }, right.Errors.ToArray());
        var lockoutLeft = await Scalar<DateTime>("SELECT LockoutEnd FROM Users WHERE NormalizedEmail = 'CARLA@EXAMPLE.COM'")
            - DateTime.UtcNow;
        Assert.IsTrue(lockoutLeft > TimeSpan.FromMinutes(14) && lockoutLeft < TimeSpan.FromMinutes(16),
            $"Locked for {lockoutLeft}, expected 15 minutes.");

        // The 15 minutes pass.
        await Execute("UPDATE Users SET LockoutEnd = NOW() - INTERVAL '1 second' WHERE NormalizedEmail = 'CARLA@EXAMPLE.COM'");
        var afterLockout = await SignIn(client, "carla@example.com", "carla-secret");

        Assert.AreEqual(HttpStatusCode.OK, afterLockout.Message.StatusCode);
        Assert.IsFalse(string.IsNullOrEmpty(afterLockout.Data.GetProperty("accessToken").GetString()));
    }

    [TestMethod]
    public async Task R2_Four_wrong_passwords_do_not_block_sign_in()
    {
        using var client = Api.CreateClient();
        await SignUp(client, "Dani", "dani@example.com", "dani-secret");

        for (var attempt = 1; attempt <= 4; attempt++)
            await SignIn(client, "dani@example.com", "wrong-password");
        var right = await SignIn(client, "dani@example.com", "dani-secret");

        Assert.AreEqual(HttpStatusCode.OK, right.Message.StatusCode);
        Assert.AreEqual(0, await Scalar<int>("SELECT AccessFailedCount FROM Users WHERE NormalizedEmail = 'DANI@EXAMPLE.COM'"));
    }

    [TestMethod]
    public async Task R2_An_unknown_email_cannot_sign_in()
    {
        using var client = Api.CreateClient();

        var signIn = await SignIn(client, "nobody@example.com", "any-password");

        Assert.AreEqual(HttpStatusCode.BadRequest, signIn.Message.StatusCode);
        CollectionAssert.AreEqual(new[] { "auth.invalid_credentials" }, signIn.Errors.ToArray());
    }

    [TestMethod]
    public async Task R2_A_password_of_8_characters_with_no_other_rule_is_accepted()
    {
        using var client = Api.CreateClient();

        var signUp = await RankingUpApi.PostAsync(client, "/api/accounts",
            new { name = "Eva", email = "eva@example.com", password = "abcdefgh" });

        Assert.AreEqual(HttpStatusCode.Created, signUp.Message.StatusCode);
    }

    [TestMethod]
    public async Task R2_A_password_shorter_than_8_characters_creates_nothing()
    {
        using var client = Api.CreateClient();
        var players = await Scalar<int>("SELECT COUNT(*) FROM Players");

        var signUp = await RankingUpApi.PostAsync(client, "/api/accounts",
            new { name = "Fabio", email = "fabio@example.com", password = "abcdefg" });

        Assert.AreEqual(HttpStatusCode.BadRequest, signUp.Message.StatusCode);
        CollectionAssert.AreEqual(new[] { "account.password_too_short" }, signUp.Errors.ToArray());
        Assert.AreEqual(8, signUp.ErrorArgs.GetProperty("min").GetInt32());
        Assert.AreEqual(0, await Scalar<int>("SELECT COUNT(*) FROM Users WHERE NormalizedEmail = 'FABIO@EXAMPLE.COM'"));
        Assert.AreEqual(players, await Scalar<int>("SELECT COUNT(*) FROM Players"));
    }

    [TestMethod]
    public async Task R2_The_same_email_cannot_sign_up_twice()
    {
        using var client = Api.CreateClient();
        await SignUp(client, "Gabi", "gabi@example.com", "gabi-secret");
        var players = await Scalar<int>("SELECT COUNT(*) FROM Players");

        var again = await RankingUpApi.PostAsync(client, "/api/accounts",
            new { name = "Gabi Two", email = "GABI@example.com", password = "other-secret" });

        Assert.AreEqual(HttpStatusCode.BadRequest, again.Message.StatusCode);
        CollectionAssert.AreEqual(new[] { "account.email_already_used" }, again.Errors.ToArray());
        Assert.AreEqual(players, await Scalar<int>("SELECT COUNT(*) FROM Players"));
    }

    private static async Task SignUp(HttpClient client, string name, string email, string password)
    {
        var signUp = await RankingUpApi.PostAsync(client, "/api/accounts", new { name, email, password });
        Assert.AreEqual(HttpStatusCode.Created, signUp.Message.StatusCode);
    }

    private static Task<ApiResponse> SignIn(HttpClient client, string email, string password)
        => RankingUpApi.PostAsync(client, "/api/tokens", new { email, password });

    private static async Task<T> Scalar<T>(string sql)
    {
        await using var connection = new NpgsqlConnection(Database.GetConnectionString());
        return (await connection.ExecuteScalarAsync<T>(sql))!;
    }

    private static async Task Execute(string sql)
    {
        await using var connection = new NpgsqlConnection(Database.GetConnectionString());
        await connection.ExecuteAsync(sql);
    }
}
