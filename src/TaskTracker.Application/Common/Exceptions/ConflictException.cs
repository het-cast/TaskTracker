namespace TaskTracker.Application.Common.Exceptions;

// Thrown when a request clashes with the current state (e.g. duplicate unique name) → 409.
public sealed class ConflictException(string message) : Exception(message);
