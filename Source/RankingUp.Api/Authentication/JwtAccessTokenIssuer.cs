using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using RankingUp.Application.Accounts;
using RankingUp.Domain.Accounts;

namespace RankingUp.Api.Authentication;

/// <summary>
/// Issues our own JWT for a signed-in user, as Equinox's <c>JwtBuilder</c> (tech plan decision 8). The subject is the
/// user's public <c>UUId</c>; there is no refresh token.
/// </summary>
public sealed class JwtAccessTokenIssuer(IOptions<JwtSettings> settings, TimeProvider timeProvider) : IAccessTokenIssuer
{
    private readonly JsonWebTokenHandler _handler = new();

    /// <remarks>JWT times are whole seconds, so the instant is truncated to the second before it is used.</remarks>
    public AccessToken Issue(User user)
    {
        var issuedAt = DateTimeOffset.FromUnixTimeSeconds(timeProvider.GetUtcNow().ToUnixTimeSeconds());
        var expiresAt = issuedAt + JwtSettings.Lifetime;

        var token = _handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = JwtSettings.Issuer,
            Audience = JwtSettings.Audience,
            Claims = new Dictionary<string, object>
            {
                [JwtRegisteredClaimNames.Sub] = user.UUId.ToString(),
                [JwtRegisteredClaimNames.Email] = user.Email,
                [JwtRegisteredClaimNames.Jti] = Guid.NewGuid().ToString(),
            },
            IssuedAt = issuedAt.UtcDateTime,
            NotBefore = issuedAt.UtcDateTime,
            Expires = expiresAt.UtcDateTime,
            SigningCredentials = new SigningCredentials(settings.Value.CreateSigningKey(), JwtSettings.Algorithm),
        });

        return new AccessToken(token, expiresAt);
    }
}
