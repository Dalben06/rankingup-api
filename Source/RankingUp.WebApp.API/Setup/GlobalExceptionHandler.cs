using Microsoft.AspNetCore.Diagnostics;
using RankingUp.Core.Domain;

namespace RankingUp.WebApp.API.Setup;

/// <summary>
/// Turns exceptions that escape a request into the API's error envelope. A <see cref="BusinessRuleException"/>
/// keeps its client-facing message with 400; anything else is logged and returns 500 without internal details.
/// </summary>
public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    private const string UnexpectedErrorMessage = "Ocorreu um erro inesperado.";

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is BusinessRuleException businessRule)
        {
            await WriteErrorAsync(httpContext, StatusCodes.Status400BadRequest, businessRule.Message, cancellationToken);
            return true;
        }

        logger.LogError(exception, "Unhandled exception on {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);
        await WriteErrorAsync(httpContext, StatusCodes.Status500InternalServerError, UnexpectedErrorMessage, cancellationToken);
        return true;
    }

    private static Task WriteErrorAsync(HttpContext httpContext, int statusCode, string error, CancellationToken cancellationToken)
    {
        httpContext.Response.StatusCode = statusCode;
        return httpContext.Response.WriteAsJsonAsync(new { success = false, errors = new[] { error } }, cancellationToken);
    }
}
