using CTRMate.Domain.Risk;

namespace CTRMate.Application.Abstractions;

public interface IMtmRepository
{
    Task<IReadOnlyList<MtmResult>> GetAsync(DateOnly valuationDate, CancellationToken ct);

    /// <summary>For each deal leg, its latest stored result before <paramref name="valuationDate"/>.</summary>
    Task<IReadOnlyList<MtmResult>> GetPreviousAsync(DateOnly valuationDate, CancellationToken ct);

    /// <summary>Valuation dates that have results, newest first.</summary>
    Task<IReadOnlyList<DateOnly>> GetValuationDatesAsync(CancellationToken ct);

    /// <summary>Deletes the results of <paramref name="valuationDate"/> and stores <paramref name="results"/>, in one transaction.</summary>
    Task ReplaceAsync(DateOnly valuationDate, IReadOnlyList<MtmResult> results, CancellationToken ct);
}
