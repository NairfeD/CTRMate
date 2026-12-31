using CTRMate.Domain.Curves;

namespace CTRMate.Application.Abstractions;

public interface ICurveRepository
{
    Task<IReadOnlyList<CurvePoint>> ListAsync(DateOnly? curveDate, int? commodityId, CancellationToken ct);

    /// <summary>All points with CurveDate on or before <paramref name="curveDateTo"/>.</summary>
    Task<IReadOnlyList<CurvePoint>> ListUpToAsync(DateOnly curveDateTo, CancellationToken ct);

    /// <summary>
    /// For every CurveDate + Commodity + Location in <paramref name="points"/>, deletes the stored points
    /// of that group and inserts the new ones, in one transaction.
    /// </summary>
    Task ReplaceAsync(IReadOnlyList<CurvePoint> points, CancellationToken ct);
}
