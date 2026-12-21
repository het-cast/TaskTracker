namespace TaskTracker.Application.Auth;

// Contract only. The implementation needs Identity's UserManager and JWT signing,
// both infrastructure concerns, so it lives in TaskTracker.Infrastructure.
public interface IAuthService
{
    Task<UserResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken);
    Task<AuthResponse> RefreshAsync(
        RefreshTokenRequest request,
        CancellationToken cancellationToken
    );
    Task LogoutAsync(RefreshTokenRequest request, CancellationToken cancellationToken);
    Task<UserResponse> GetCurrentUserAsync(CancellationToken cancellationToken);
}
