namespace TaskTracker.Application.Common.Exceptions;

// → 400 with an "errors" dictionary, same shape as automatic [ApiController] validation.
// Used for rules DataAnnotations can't express (e.g. Identity's password policy).
public sealed class ValidationException : Exception
{
    public ValidationException(IReadOnlyDictionary<string, string[]> errors)
        : base("One or more validation errors occurred.")
    {
        Errors = errors;
    }

    public IReadOnlyDictionary<string, string[]> Errors { get; }
}
