using CTRMate.Application.Abstractions;
using CTRMate.Application.Curves;
using CTRMate.Application.Tests.Deals;
using CTRMate.Domain.Curves;

namespace CTRMate.Application.Tests.Curves;

public class CurveServiceTests
{
    private sealed class FakeCurves : ICurveRepository
    {
        public List<CurvePoint> Points { get; } = [];

        public Task<IReadOnlyList<CurvePoint>> ListAsync(DateOnly? curveDate, int? commodityId, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<CurvePoint>>(Points
                .Where(p => curveDate is null || p.CurveDate == curveDate)
                .Where(p => commodityId is null || p.CommodityId == commodityId)
                .ToList());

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

    private readonly FakeCurves _curves = new();
    private readonly CurveService _service;

    public CurveServiceTests() => _service = new CurveService(_curves, new FakeMasterData());

    private const string Header = "CurveDate,Commodity,Location,DeliveryMonth,Price\n";

    [Fact]
    public async Task Upload_replaces_only_the_same_date_commodity_and_location()
    {
        await _service.UploadAsync(Header + "2027-01-15,PWR,NORTH-PWR,2027-02,55\n2027-01-15,NG,GULF-GAS,2027-02,3.1\n", CancellationToken.None);

        var result = await _service.UploadAsync(Header + "2027-01-15,PWR,NORTH-PWR,2027-03,57\n", CancellationToken.None);

        result.Value.Should().BeEquivalentTo(new CurveUploadResult(1, 1, [new DateOnly(2027, 1, 15)]));
        _curves.Points.Should().HaveCount(2);
        _curves.Points.Should().ContainSingle(p => p.CommodityId == 1).Which.Price.Should().Be(57m);
        _curves.Points.Should().ContainSingle(p => p.CommodityId == 2);
    }

    [Fact]
    public async Task Rejected_file_imports_nothing_and_lists_row_errors()
    {
        var result = await _service.UploadAsync(Header + "2027-01-15,PWR,NORTH-PWR,2027-02,55\nbad,PWR,NORTH-PWR,2027-02,55\n", CancellationToken.None);

        result.Error!.Kind.Should().Be(ErrorKind.Validation);
        result.Error.Fields!.Keys.Should().Equal("row 3");
        _curves.Points.Should().BeEmpty();
    }

    [Fact]
    public async Task List_returns_codes_and_filters()
    {
        await _service.UploadAsync(Header + "2027-01-15,PWR,NORTH-PWR,2027-02,55\n2027-01-16,NG,GULF-GAS,2027-02,3.1\n", CancellationToken.None);

        var all = await _service.ListAsync(null, null, CancellationToken.None);
        all.Should().HaveCount(2);
        all[0].Should().Be(new CurvePointDto(new DateOnly(2027, 1, 15), "PWR", "NORTH-PWR", new DateOnly(2027, 2, 1), 55m));
        (await _service.ListAsync(new DateOnly(2027, 1, 16), null, CancellationToken.None)).Should().ContainSingle();
        (await _service.ListAsync(null, "ng", CancellationToken.None)).Should().ContainSingle();
    }
}
