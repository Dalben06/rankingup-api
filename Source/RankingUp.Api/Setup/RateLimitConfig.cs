using System.Threading.RateLimiting;
using RankingUp.Api.Errors;

namespace RankingUp.Api.Setup
{
    /// <summary>
    /// Rate limits per client IP on the public account endpoints (plan step 4.1a): sign-up and sign-in. A request over
    /// the limit answers 429 with <see cref="RequestErrors.TooManyRequests"/>. The client IP is the real one when the
    /// API runs behind a reverse proxy (<see cref="ReverseProxyConfig"/>).
    /// </summary>
    public static class RateLimitConfig
    {
        public const string SignUpPolicy = "sign-up";
        public const string SignInPolicy = "sign-in";

        public static void AddRateLimits(this IServiceCollection services, IConfiguration configuration)
        {
            var settings = configuration.GetSection(RateLimitSettings.SectionName).Get<RateLimitSettings>()
                ?? new RateLimitSettings();

            services.AddRateLimiter(options =>
            {
                options.AddPolicy(SignUpPolicy, context => PerClientIp(context, settings.SignUpsPerHour, TimeSpan.FromHours(1)));
                options.AddPolicy(SignInPolicy, context => PerClientIp(context, settings.SignInsPerMinute, TimeSpan.FromMinutes(1)));
                options.OnRejected = (context, cancellationToken) =>
                {
                    context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                    return new ValueTask(context.HttpContext.Response.WriteAsJsonAsync(
                        ErrorResponse.Envelope(RequestErrors.TooManyRequests), cancellationToken));
                };
            });
        }

        private static RateLimitPartition<string> PerClientIp(HttpContext context, int permits, TimeSpan window)
            => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = permits, Window = window, QueueLimit = 0 });
    }

    /// <summary>Section <c>RateLimits</c>: requests allowed per client IP.</summary>
    public sealed class RateLimitSettings
    {
        public const string SectionName = "RateLimits";

        public int SignUpsPerHour { get; init; } = 5;

        public int SignInsPerMinute { get; init; } = 10;
    }
}
