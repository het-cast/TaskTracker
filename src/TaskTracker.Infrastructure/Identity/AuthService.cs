using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TaskTracker.Application.Auth;
using TaskTracker.Application.Common.Exceptions;
using TaskTracker.Application.Common.Interfaces;
using TaskTracker.Application.Common.Security;
using TaskTracker.Infrastructure.Persistence;

namespace TaskTracker.Infrastructure.Identity;

internal sealed class AuthService : IAuthService
{
    // One generic message for unknown email, wrong password and lockout: a specific message
    // ("no such user") lets attackers enumerate which emails have accounts.
    private const string InvalidCredentials = "Invalid email or password.";
    private const string InvalidRefreshToken = "Invalid or expired refresh token.";

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly AppDbContext _dbContext;
    private readonly JwtTokenGenerator _jwtTokenGenerator;
    private readonly ICurrentUserService _currentUser;
    private readonly JwtOptions _jwtOptions;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        AppDbContext dbContext,
        JwtTokenGenerator jwtTokenGenerator,
        ICurrentUserService currentUser,
        IOptions<JwtOptions> jwtOptions,
        TimeProvider timeProvider,
        ILogger<AuthService> logger
    )
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _dbContext = dbContext;
        _jwtTokenGenerator = jwtTokenGenerator;
        _currentUser = currentUser;
        _jwtOptions = jwtOptions.Value;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    private DateTime UtcNow => _timeProvider.GetUtcNow().UtcDateTime;

    public async Task<UserResponse> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken
    )
    {
        string email = request.Email.Trim();
        ApplicationUser user = new() { UserName = email, Email = email };

        // CreateAsync and AddToRoleAsync each call SaveChanges. Without a transaction a failure
        // in the second leaves a user with no role. UserManager's store uses the SAME scoped
        // AppDbContext, so it joins this transaction automatically.
        await using IDbContextTransaction transaction =
            await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        // Identity hashes the password (PBKDF2) and enforces the password policy + unique email.
        // Note: Identity's APIs take no CancellationToken.
        IdentityResult created = await _userManager.CreateAsync(user, request.Password);
        if (!created.Succeeded)
        {
            throw ToException(created);
        }

        IdentityResult roleAdded = await _userManager.AddToRoleAsync(user, Roles.User);
        if (!roleAdded.Succeeded)
        {
            throw ToException(roleAdded);
        }

        await transaction.CommitAsync(cancellationToken);

        return new UserResponse(user.Id, email, [Roles.User]);
    }

    public async Task<AuthResponse> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken
    )
    {
        ApplicationUser user =
            await _userManager.FindByEmailAsync(request.Email.Trim())
            ?? throw new UnauthorizedException(InvalidCredentials);

        // CheckPasswordSignInAsync (not UserManager.CheckPasswordAsync): it also enforces
        // lockout. lockoutOnFailure: true counts failures; after 5 the account is locked.
        SignInResult result = await _signInManager.CheckPasswordSignInAsync(
            user,
            request.Password,
            lockoutOnFailure: true
        );

        if (!result.Succeeded)
        {
            if (result.IsLockedOut)
            {
                // Log the id, not the email (PII doesn't belong in logs).
                _logger.LogWarning("Login rejected: user {UserId} is locked out", user.Id);
            }

            throw new UnauthorizedException(InvalidCredentials);
        }

        return await IssueTokensAsync(user, cancellationToken);
    }

    public async Task<AuthResponse> RefreshAsync(
        RefreshTokenRequest request,
        CancellationToken cancellationToken
    )
    {
        string tokenHash = HashToken(request.RefreshToken);
        DateTime utcNow = UtcNow;

        RefreshToken stored =
            await _dbContext
                .RefreshTokens.AsNoTracking()
                .FirstOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken)
            ?? throw new UnauthorizedException(InvalidRefreshToken);

        if (stored.RevokedAtUtc is not null)
        {
            // REUSE DETECTION. A rotated token is never sent again by the legitimate client,
            // so seeing it means it was copied. We can't tell attacker from victim,
            // so kill every session of this user; the real user just logs in again.
            await RevokeAllActiveTokensAsync(stored.UserId, utcNow, cancellationToken);
            _logger.LogWarning(
                "Revoked refresh token reused for user {UserId}; all sessions revoked",
                stored.UserId
            );
            throw new UnauthorizedException(InvalidRefreshToken);
        }

        if (stored.ExpiresAtUtc <= utcNow)
        {
            throw new UnauthorizedException(InvalidRefreshToken);
        }

        ApplicationUser? user = await _userManager.FindByIdAsync(stored.UserId.ToString());
        if (user is null || await _userManager.IsLockedOutAsync(user))
        {
            throw new UnauthorizedException(InvalidRefreshToken);
        }

        await using IDbContextTransaction transaction =
            await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        // ROTATION as an atomic compare-and-set: "revoke it only if still active". If two
        // requests race with the same token, only one UPDATE matches a row; the loser gets 401.
        // A plain "load, check, save" would let both through and mint two token pairs.
        int revokedCount = await _dbContext
            .RefreshTokens.Where(t => t.Id == stored.Id && t.RevokedAtUtc == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(t => t.RevokedAtUtc, (DateTime?)utcNow),
                cancellationToken
            );

        if (revokedCount == 0)
        {
            throw new UnauthorizedException(InvalidRefreshToken); // disposing rolls back
        }

        AuthResponse response = await IssueTokensAsync(user, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return response;
    }

    public async Task LogoutAsync(RefreshTokenRequest request, CancellationToken cancellationToken)
    {
        string tokenHash = HashToken(request.RefreshToken);
        DateTime utcNow = UtcNow;

        // Always succeeds (204), even for unknown tokens: logout is idempotent and the
        // response must not reveal whether a token was valid. The access token stays valid
        // until it expires (max 15 min): that's the accepted JWT trade-off.
        await _dbContext
            .RefreshTokens.Where(t => t.TokenHash == tokenHash && t.RevokedAtUtc == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(t => t.RevokedAtUtc, (DateTime?)utcNow),
                cancellationToken
            );
    }

    public async Task<UserResponse> GetCurrentUserAsync(CancellationToken cancellationToken)
    {
        ApplicationUser user =
            await _userManager.FindByIdAsync(_currentUser.UserId.ToString())
            ?? throw new UnauthorizedException("No authenticated user.");

        IList<string> roles = await _userManager.GetRolesAsync(user);
        return new UserResponse(user.Id, user.Email ?? string.Empty, [.. roles.Order()]);
    }

    private async Task<AuthResponse> IssueTokensAsync(
        ApplicationUser user,
        CancellationToken cancellationToken
    )
    {
        // Roles are read fresh at every login/refresh, so a role change takes effect
        // within one access-token lifetime.
        IList<string> roles = await _userManager.GetRolesAsync(user);
        AccessToken accessToken = _jwtTokenGenerator.CreateAccessToken(user, roles);

        // 64 random bytes from a CSPRNG (never Random / Guid.NewGuid for secrets),
        // Base64Url so it is safe in JSON and URLs.
        string refreshToken = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(64));
        DateTime utcNow = UtcNow;
        RefreshToken entity = new()
        {
            UserId = user.Id,
            TokenHash = HashToken(refreshToken),
            CreatedAtUtc = utcNow,
            ExpiresAtUtc = utcNow.Add(_jwtOptions.RefreshTokenLifetime),
        };

        _dbContext.RefreshTokens.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new AuthResponse(
            accessToken.Value,
            accessToken.ExpiresAtUtc,
            refreshToken,
            entity.ExpiresAtUtc
        );
    }

    private async Task RevokeAllActiveTokensAsync(
        Guid userId,
        DateTime utcNow,
        CancellationToken cancellationToken
    )
    {
        await _dbContext
            .RefreshTokens.Where(t => t.UserId == userId && t.RevokedAtUtc == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(t => t.RevokedAtUtc, (DateTime?)utcNow),
                cancellationToken
            );
    }

    // A FAST hash (SHA-256) is fine here, unlike passwords: the input is 512 random bits,
    // so there is nothing to brute-force. Slow hashing only protects LOW-entropy secrets.
    private static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static Exception ToException(IdentityResult result)
    {
        // UserName == Email, so a duplicate shows up as either code.
        if (
            result.Errors.Any(e =>
                e.Code
                    is nameof(IdentityErrorDescriber.DuplicateEmail)
                        or nameof(IdentityErrorDescriber.DuplicateUserName)
            )
        )
        {
            return new ConflictException("An account with this email already exists.");
        }

        // Group Identity's error codes under the request field they belong to, so the 400
        // looks like normal model validation: { "errors": { "Password": [...] } }.
        Dictionary<string, string[]> errors = result
            .Errors.GroupBy(e =>
                e.Code.StartsWith("Password", StringComparison.Ordinal) ? "Password"
                : e.Code.Contains("Email", StringComparison.Ordinal)
                || e.Code.Contains("UserName", StringComparison.Ordinal)
                    ? "Email"
                : "General"
            )
            .ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray());

        return new ValidationException(errors);
    }
}
