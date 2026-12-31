namespace CTRMate.Application.Abstractions;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}
