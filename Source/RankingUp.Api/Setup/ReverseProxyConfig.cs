using Microsoft.AspNetCore.HttpOverrides;

namespace RankingUp.Api.Setup
{
    /// <summary>
    /// The API behind a reverse proxy (plan step 4.1a): the client's IP and scheme come from the proxy's headers, so
    /// logs and the rate limits see the real client. Only proxies inside <see cref="ReverseProxySettings.TrustedNetworks"/>
    /// are believed; with none configured, only loopback is (the framework's default).
    /// </summary>
    public static class ReverseProxyConfig
    {
        public static void AddReverseProxy(this IServiceCollection services, IConfiguration configuration)
        {
            var settings = configuration.GetSection(ReverseProxySettings.SectionName).Get<ReverseProxySettings>()
                ?? new ReverseProxySettings();

            services.Configure<ForwardedHeadersOptions>(options =>
            {
                options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
                if (!string.IsNullOrWhiteSpace(settings.ClientIpHeader))
                    options.ForwardedForHeaderName = settings.ClientIpHeader;
                if (settings.TrustedNetworks.Length == 0)
                    return;

                options.KnownIPNetworks.Clear();
                options.KnownProxies.Clear();
                foreach (var network in settings.TrustedNetworks)
                    options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));
            });
        }
    }

    /// <summary>Section <c>ReverseProxy</c>; set per environment (environment variables), never versioned.</summary>
    public sealed class ReverseProxySettings
    {
        public const string SectionName = "ReverseProxy";

        /// <summary>The header that carries the client's IP; empty means <c>X-Forwarded-For</c>.</summary>
        public string? ClientIpHeader { get; init; }

        /// <summary>The networks (CIDR, e.g. <c>172.16.0.0/12</c>) the proxy connects from.</summary>
        public string[] TrustedNetworks { get; init; } = [];
    }
}
