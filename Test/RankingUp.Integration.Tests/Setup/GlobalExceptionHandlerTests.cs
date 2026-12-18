using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using RankingUp.Api.Setup;
using RankingUp.Domain.Clubs;
using RankingUp.Domain.Common;
using System.Text.Json;

namespace RankingUp.Integration.Tests.Setup;

/// <summary>Exceptions that escape a request still answer with a catalog code and no text (plan steps 3.4b and 3.4c).</summary>
[TestClass]
public class GlobalExceptionHandlerTests
{
    [TestMethod]
    public async Task A_business_rule_answers_400_with_its_code()
    {
        var (status, body) = await Handle(new BusinessRuleException(ClubErrors.NotFound));

        Assert.AreEqual(StatusCodes.Status400BadRequest, status);
        Assert.AreEqual("""{"success":false,"errors":[{"code":"club.not_found","args":{}}]}""", body);
    }

    [TestMethod]
    public async Task A_body_too_large_keeps_413_with_request_body_too_large()
    {
        var (status, body) = await Handle(new BadHttpRequestException("Request body too large.", StatusCodes.Status413PayloadTooLarge));

        Assert.AreEqual(StatusCodes.Status413PayloadTooLarge, status);
        Assert.AreEqual("""{"success":false,"errors":[{"code":"request.body_too_large","args":{}}]}""", body);
    }

    [TestMethod]
    public async Task Another_request_the_server_refuses_to_read_keeps_its_status_with_request_invalid()
    {
        var (status, body) = await Handle(new BadHttpRequestException("Unexpected end of request content."));

        Assert.AreEqual(StatusCodes.Status400BadRequest, status);
        Assert.AreEqual("""{"success":false,"errors":[{"code":"request.invalid","args":{}}]}""", body);
    }

    [TestMethod]
    public async Task An_unexpected_exception_answers_500_with_server_unexpected_error_and_no_details()
    {
        var (status, body) = await Handle(new InvalidOperationException("Connection refused at 10.0.0.1"));

        Assert.AreEqual(StatusCodes.Status500InternalServerError, status);
        Assert.AreEqual("""{"success":false,"errors":[{"code":"server.unexpected_error","args":{}}]}""", body);
    }

    private static async Task<(int Status, string Body)> Handle(Exception exception)
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        var handled = await new GlobalExceptionHandler(NullLogger<GlobalExceptionHandler>.Instance)
            .TryHandleAsync(context, exception, CancellationToken.None);

        Assert.IsTrue(handled);
        context.Response.Body.Position = 0;
        var body = await new StreamReader(context.Response.Body).ReadToEndAsync();
        return (context.Response.StatusCode, JsonSerializer.Serialize(JsonDocument.Parse(body).RootElement));
    }
}
