namespace CTRMate.Application.Abstractions;

public interface IDemoData
{
    /// <summary>Deletes all data and loads the demo seed again. Returns the seeded curve dates, oldest first.</summary>
    Task<IReadOnlyList<DateOnly>> ResetAsync(DateOnly today, CancellationToken ct);
}
