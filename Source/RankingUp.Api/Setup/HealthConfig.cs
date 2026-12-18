using System.Reflection;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace RankingUp.Api.Setup
{
    /// <summary>
    /// The health endpoints (plan step 4.1a): <c>/health/live</c> only says the process answers, <c>/health/ready</c>
    /// also checks the database. Both answer <c>{ status, commit }</c>, so an environment shows the version it runs.
    /// </summary>
    public static class HealthConfig
    {
        /// <summary>
        /// The commit the API was built from: the part of the informational version after <c>+</c>, set from git by
        /// the SDK, or from the image's <c>GIT_COMMIT</c> build argument (the image has no <c>.git</c>).
        /// </summary>
        public static readonly string Commit = ReadCommit(typeof(HealthConfig).Assembly);

        public static void MapHealthEndpoints(this IEndpointRouteBuilder endpoints)
        {
            endpoints.MapHealthChecks("/health/live", new HealthCheckOptions
            {
                Predicate = _ => false,
                ResponseWriter = WriteAsync,
            });
            endpoints.MapHealthChecks("/health/ready", new HealthCheckOptions { ResponseWriter = WriteAsync });
        }

        public static string ReadCommit(Assembly assembly)
        {
            var version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
            var separator = version?.IndexOf('+') ?? -1;
            return separator < 0 ? "unknown" : version![(separator + 1)..];
        }

        private static Task WriteAsync(HttpContext context, HealthReport report)
            => context.Response.WriteAsJsonAsync(new { status = report.Status.ToString(), commit = Commit });
    }
}
