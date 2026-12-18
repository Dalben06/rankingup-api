using Microsoft.IdentityModel.Tokens;
using System.Text;

namespace RankingUp.Api.Authentication;

/// <summary>
/// The JWT we issue and accept (tech plan decision 8): HS256, valid 7 days, fixed issuer and audience. Only the signing
/// key is configured, through User Secrets or the <c>Jwt__SigningKey</c> environment variable, never in
/// <c>appsettings*.json</c>.
/// </summary>
public sealed class JwtSettings
{
    public const string SectionName = "Jwt";
    public const string Issuer = "rankingup-api";
    public const string Audience = "rankingup-app";
    public const string Algorithm = SecurityAlgorithms.HmacSha256;

    /// <summary>HS256 needs a key of at least 256 bits.</summary>
    public const int MinimumKeyBytes = 32;

    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(7);

    public string SigningKey { get; set; } = string.Empty;

    public bool HasValidSigningKey => Encoding.UTF8.GetByteCount(SigningKey) >= MinimumKeyBytes;

    public SymmetricSecurityKey CreateSigningKey() => new(Encoding.UTF8.GetBytes(SigningKey));
}
