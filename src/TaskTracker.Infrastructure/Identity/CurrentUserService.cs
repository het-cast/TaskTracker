using Microsoft.AspNetCore.Http;
using Microsoft.IdentityModel.JsonWebTokens;
using TaskTracker.Application.Common.Exceptions;
using TaskTracker.Application.Common.Interfaces;

namespace TaskTracker.Infrastructure.Identity;

// Lives next to JwtTokenGenerator on purpose: the layer that WRITES the "sub" claim
// is the one that READS it, so the claim format is known in exactly one place.
internal sealed class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Guid UserId
    {
        get
        {
            // HttpContext.User was filled by the JwtBearer middleware AFTER the signature,
            // issuer, audience and expiry checks passed, so these claims can be trusted.
            string? subject = _httpContextAccessor
                .HttpContext?.User.FindFirst(JwtRegisteredClaimNames.Sub)
                ?.Value;

            return Guid.TryParse(subject, out Guid userId)
                ? userId
                : throw new UnauthorizedException("No authenticated user.");
        }
    }
}
