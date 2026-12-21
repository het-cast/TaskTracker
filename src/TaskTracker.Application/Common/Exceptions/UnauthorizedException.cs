namespace TaskTracker.Application.Common.Exceptions;

// → 401. Bad credentials, invalid/expired/revoked refresh token, no authenticated user.
public sealed class UnauthorizedException(string message) : Exception(message);
