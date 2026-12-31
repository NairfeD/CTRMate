namespace CTRMate.Domain.Common;

/// <summary>
/// Thrown when an operation would break a domain rule.
/// </summary>
public class DomainException(string message) : Exception(message);
