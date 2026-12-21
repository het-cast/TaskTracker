using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using TaskTracker.Application.Auth;
using TaskTracker.Application.Common.Interfaces;
using TaskTracker.Infrastructure.Identity;
using TaskTracker.Infrastructure.Persistence;

namespace TaskTracker.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        string connectionString =
            configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException(
                "Connection string 'Default' is not configured"
            );

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString).UseSnakeCaseNamingConvention()
        );

        services.AddScoped<IApplicationDbContext>(serviceProvider =>
            serviceProvider.GetRequiredService<AppDbContext>()
        );

        // Abstract clock: production uses the system clock; tests can inject a fake one to
        // check expiry logic without waiting 15 minutes.
        services.AddSingleton(TimeProvider.System);

        services.AddIdentityAuthentication();

        return services;
    }

    private static void AddIdentityAuthentication(this IServiceCollection services)
    {
        // ValidateOnStart: missing/short SigningKey → the app refuses to start (fail fast),
        // just like the missing connection string above.
        services
            .AddOptions<JwtOptions>()
            .BindConfiguration(JwtOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        // AddIdentityCore, NOT AddIdentity: AddIdentity also registers COOKIE authentication
        // and makes it the default scheme, which fights JWT in an API.
        services
            .AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;

                // NIST SP 800-63B: length beats composition rules. "Password1!" passes classic
                // rules and is in every cracking list; a 12+ char passphrase is far stronger.
                options.Password.RequiredLength = 12;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;

                // Slows online brute force per account. (Per-IP rate limiting is the other half.)
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                options.Lockout.AllowedForNewUsers = true;
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<AppDbContext>()
            .AddSignInManager(); // for CheckPasswordSignInAsync (password check + lockout)

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();

        // Configure the bearer handler FROM JwtOptions (resolved from DI), so issuing and
        // validating can never use different issuer/audience/key values.
        services
            .AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>(
                (bearerOptions, jwtOptions) =>
                {
                    JwtOptions jwt = jwtOptions.Value;

                    // Keep claim names as written ("sub", "role") instead of renaming them to
                    // http://schemas.xmlsoap.org/... URIs.
                    bearerOptions.MapInboundClaims = false;

                    bearerOptions.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidIssuer = jwt.Issuer,
                        ValidateAudience = true,
                        ValidAudience = jwt.Audience,
                        ValidateIssuerSigningKey = true,
                        IssuerSigningKey = jwt.CreateSigningKey(),
                        // Only accept what we issue: blocks algorithm-confusion tricks.
                        ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                        ValidateLifetime = true,
                        // Default skew is 5 MINUTES: a "15 min" token would live 20. Keep a
                        // small allowance for clock drift between servers.
                        ClockSkew = TimeSpan.FromSeconds(30),
                        NameClaimType = JwtRegisteredClaimNames.Email,
                        RoleClaimType = JwtClaims.Role, // makes [Authorize(Roles)] / RequireRole work
                    };
                }
            );

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddSingleton<JwtTokenGenerator>(); // stateless; options + clock are singletons
    }
}
