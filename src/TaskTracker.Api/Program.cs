using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using TaskTracker.Api.Authorization;
using TaskTracker.Api.ExceptionHandling;
using TaskTracker.Application;
using TaskTracker.Application.Common.Security;
using TaskTracker.Infrastructure;
using TaskTracker.Infrastructure.Identity;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder
    .Services.AddControllers()
    .AddJsonOptions(options =>
    {
        // Enums as "InProgress" instead of 1, in both responses and request bodies.
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());

        // Malformed JSON → generic "The input was not valid." instead of the raw
        // System.Text.Json message, which exposes internal type names
        // (TaskTracker.Domain.Enums.TaskItemStatus). The error key ("$.status") still
        // tells the client which field is wrong.
        options.AllowInputFormatterExceptionMessages = false;
    });
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails(); // standard RFC 9457 error format
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder
    .Services.AddAuthorizationBuilder()
    // SECURE BY DEFAULT: every endpoint requires an authenticated user unless it explicitly
    // says [AllowAnonymous]. A new controller someone forgets to protect is protected anyway.
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
    .AddPolicy(Policies.AdminOnly, policy => policy.RequireRole(Roles.Admin));

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration); // also registers Identity + JwtBearer

WebApplication app = builder.Build();

app.UseExceptionHandler(); // FIRST: it can only catch exceptions from middleware registered after it

// The JwtBearer handler answers 401/403 with an EMPTY body. With AddProblemDetails registered,
// this turns every empty 4xx/5xx into ProblemDetails, so clients get one error format.
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    // The fallback policy would otherwise require a token for the OpenAPI document too.
    app.MapOpenApi().AllowAnonymous();

    await app.Services.SeedDevelopmentAdminAsync();
}

app.UseHttpsRedirection();

// Order matters: first find out WHO the caller is (validate the JWT, fill HttpContext.User),
// then decide WHAT they may do.
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

await app.RunAsync();
