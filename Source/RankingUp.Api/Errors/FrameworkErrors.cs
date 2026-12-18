using Microsoft.AspNetCore.Diagnostics;

namespace RankingUp.Api.Errors
{
    /// <summary>
    /// The error envelope for the responses the framework answers by itself, which would otherwise have an empty body:
    /// an unknown route (404), a wrong method (405), a body that is too large (413) or not JSON (415), and any other
    /// error status. Controllers and the exception handler write their own envelope, so a response that already has a
    /// body is left as it is.
    /// </summary>
    public static class FrameworkErrors
    {
        public static string CodeFor(int statusCode) => statusCode switch
        {
            StatusCodes.Status404NotFound => RequestErrors.RouteNotFound,
            StatusCodes.Status405MethodNotAllowed => RequestErrors.MethodNotAllowed,
            StatusCodes.Status413PayloadTooLarge => RequestErrors.BodyTooLarge,
            StatusCodes.Status415UnsupportedMediaType => RequestErrors.UnsupportedMediaType,
            StatusCodes.Status429TooManyRequests => RequestErrors.TooManyRequests,
            >= 500 => ServerErrors.UnexpectedError,
            _ => RequestErrors.Invalid,
        };

        /// <summary>The handler of <c>UseStatusCodePages</c>: runs only for 400–599 responses without a body.</summary>
        public static Task WriteEnvelopeAsync(StatusCodeContext context)
        {
            var response = context.HttpContext.Response;
            return response.WriteAsJsonAsync(ErrorResponse.Envelope(CodeFor(response.StatusCode)));
        }
    }
}
