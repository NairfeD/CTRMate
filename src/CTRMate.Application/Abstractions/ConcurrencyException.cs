namespace CTRMate.Application.Abstractions;

/// <summary>Thrown by a repository when a row was changed by someone else since it was read.</summary>
public sealed class ConcurrencyException(Exception inner)
    : Exception("The record was changed by someone else. Reload and try again.", inner);
