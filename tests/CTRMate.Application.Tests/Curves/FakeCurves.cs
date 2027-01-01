using CTRMate.Application.Abstractions;
using CTRMate.Domain.Curves;

namespace CTRMate.Application.Tests.Curves;

internal sealed class FakeCurves : ICurveRepository
{
    public List<CurvePoint> Points { get; } = [];

    public Task<IReadOnlyList<CurvePoint>> ListAsync(DateOnly? curveDate, int? commodityId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<CurvePoint>>(Points
            .Where(p => curveDate is null || p.CurveDate == curveDate)
            .Where(p => commodityId is null || p.CommodityId == commodityId)
            .ToList());

    public Task<IReadOnlyList<CurvePoint>> ListUpToAsync(DateOnly curveDateTo, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<CurvePoint>>(Points.Where(p => p.CurveDate <= curveDateTo).ToList());

    public Task ReplaceAsync(IReadOnlyList<CurvePoint> points, CancellationToken ct)
    {
        foreach (var key in points.Select(p => (p.CurveDate, p.CommodityId, p.LocationId)).Distinct())
        {
            Points.RemoveAll(p => (p.CurveDate, p.CommodityId, p.LocationId) == key);
        }

        Points.AddRange(points);
        return Task.CompletedTask;
    }
}
