namespace TaskTracker.Infrastructure.Identity;

internal static class JwtClaims
{
    // Short JWT-style claim name. We turn off inbound claim mapping, so tokens are read
    // exactly as written instead of being renamed to long XML-schema URIs.
    public const string Role = "role";
}
