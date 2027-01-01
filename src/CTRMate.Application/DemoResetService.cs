using CTRMate.Application.Abstractions;
using CTRMate.Application.Risk;

namespace CTRMate.Application;

public sealed record DemoResetResult(DateOnly Today, IReadOnlyList<MtmRunResultDto> MtmRuns);

/// <summary>Nightly demo reset: reload seed data, then rebuild MTM history for the seeded curve dates and today.</summary>
public sealed class DemoResetService(IDemoData demoData, MtmService mtm, IClock clock)
{
    public async Task<DemoResetResult> ResetAsync(CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(clock.UtcNow.UtcDateTime);
        var curveDates = await demoData.ResetAsync(today, ct);

        var runs = new List<MtmRunResultDto>();
        foreach (var date in curveDates.Where(d => d < today).Order().Append(today))
        {
            runs.Add(await mtm.RunAsync(date, ct));
        }

        return new DemoResetResult(today, runs);
    }
}
