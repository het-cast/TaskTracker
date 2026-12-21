using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using TaskTracker.Application.Common.Exceptions;

namespace TaskTracker.Api.ExceptionHandling;

// One place that turns exceptions into consistent HTTP error responses.
// No try/catch in every controller.
internal sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly IProblemDetailsService _problemDetailsService;
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(
        IProblemDetailsService problemDetailsService,
        ILogger<GlobalExceptionHandler> logger
    )
    {
        _problemDetailsService = problemDetailsService;
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken
    )
    {
        (int statusCode, string title) = exception switch
        {
            ValidationException => (
                StatusCodes.Status400BadRequest,
                "One or more validation errors occurred."
            ),
            UnauthorizedException => (StatusCodes.Status401Unauthorized, "Unauthorized"),
            NotFoundException => (StatusCodes.Status404NotFound, "Resource not found"),
            ConflictException => (StatusCodes.Status409Conflict, "Conflict"),
            _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred"),
        };

        if (statusCode == StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(
                exception,
                "Unhandled exception for {Method} {Path}",
                httpContext.Request.Method,
                httpContext.Request.Path
            );
        }

        httpContext.Response.StatusCode = statusCode;

        return await _problemDetailsService.TryWriteAsync(
            new ProblemDetailsContext
            {
                HttpContext = httpContext,
                Exception = exception,
                ProblemDetails = CreateProblemDetails(exception, statusCode, title),
            }
        );
    }

    private static ProblemDetails CreateProblemDetails(
        Exception exception,
        int statusCode,
        string title
    )
    {
        // Same body shape as automatic [ApiController] validation errors: { "errors": {...} }.
        // Clients handle every 400 the same way.
        if (exception is ValidationException validationException)
        {
            return new HttpValidationProblemDetails(
                validationException.Errors.ToDictionary(e => e.Key, e => e.Value)
            )
            {
                Status = statusCode,
                Title = title,
            };
        }

        return new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            // Never leak internal exception messages or stack traces for 500s.
            Detail = statusCode == StatusCodes.Status500InternalServerError ? null : exception.Message,
        };
    }
}
