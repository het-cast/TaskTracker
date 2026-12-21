using System.Security.Claims;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace TaskTracker.Infrastructure.Identity;

internal sealed record AccessToken(string Value, DateTime ExpiresAtUtc);

internal sealed class JwtTokenGenerator
{
    // JsonWebTokenHandler is the modern handler (faster, async validation) and what
    // JwtBearer uses since .NET 8. JwtSecurityTokenHandler is legacy. It is thread-safe.
    private static readonly JsonWebTokenHandler TokenHandler = new();

    private readonly JwtOptions _options;
    private readonly TimeProvider _timeProvider;

    public JwtTokenGenerator(IOptions<JwtOptions> options, TimeProvider timeProvider)
    {
        _options = options.Value;
        _timeProvider = timeProvider;
    }

    public AccessToken CreateAccessToken(ApplicationUser user, IEnumerable<string> roles)
    {
        DateTime utcNow = _timeProvider.GetUtcNow().UtcDateTime;
        DateTime expiresAtUtc = utcNow.Add(_options.AccessTokenLifetime);
        string email =
            user.Email ?? throw new InvalidOperationException($"User {user.Id} has no email.");

        // Keep the payload small and NON-secret: anyone can base64-decode it.
        List<Claim> claims =
        [
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()), // who: the stable user id
            new(JwtRegisteredClaimNames.Email, email),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()), // unique token id
        ];
        claims.AddRange(roles.Select(role => new Claim(JwtClaims.Role, role)));

        SecurityTokenDescriptor descriptor = new()
        {
            Subject = new ClaimsIdentity(claims),
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            IssuedAt = utcNow,
            NotBefore = utcNow,
            Expires = expiresAtUtc,
            // HS256 = one shared secret signs AND verifies. Fine when the same app does both.
            // If other services must verify our tokens, switch to RS256 (private key signs,
            // public key verifies) so the secret never leaves this service.
            SigningCredentials = new SigningCredentials(
                _options.CreateSigningKey(),
                SecurityAlgorithms.HmacSha256
            ),
        };

        return new AccessToken(TokenHandler.CreateToken(descriptor), expiresAtUtc);
    }
}
