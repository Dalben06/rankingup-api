using Microsoft.AspNetCore.Diagnostics;
using RankingUp.Api.Errors;
using RankingUp.Domain.Common;

namespace RankingUp.Api.Setup;

/// <summary>
/// Turns exceptions that escape a request into the API's error envelope. A <see cref="BusinessRuleException"/>
/// returns its code with 400; a request the server refuses to read (<see cref="BadHttpRequestException"/>, e.g. a body
/// that is too large) keeps its status with the code of <see cref="FrameworkErrors"/>; anything else is logged and
/// returns 500 with <see cref="ServerErrors.UnexpectedError"/> and no internal details.
/// </summary>
public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is BusinessRuleException businessRule)
        {
            await WriteErrorAsync(httpContext, StatusCodes.Status400BadRequest, businessRule.Code, cancellationToken);
            return true;
        }

        if (exception is BadHttpRequestException badRequest)
        {
            await WriteErrorAsync(httpContext, badRequest.StatusCode, FrameworkErrors.CodeFor(badRequest.StatusCode), cancellationToken);
            return true;
        }

        logger.LogError(exception, "Unhandled exception on {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);
        await WriteErrorAsync(httpContext, StatusCodes.Status500InternalServerError, ServerErrors.UnexpectedError, cancellationToken);
        return true;
    }

    private static Task WriteErrorAsync(HttpContext httpContext, int statusCode, string code, CancellationToken cancellationToken)
    {
        httpContext.Response.StatusCode = statusCode;
        return httpContext.Response.WriteAsJsonAsync(ErrorResponse.Envelope(code), cancellationToken);
    }
}
