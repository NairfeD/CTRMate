using CTRMate.Application.Abstractions;
using CTRMate.Application.Risk;
using CTRMate.Application.Tests.Curves;
using CTRMate.Application.Tests.Deals;
using CTRMate.Domain.Curves;
using CTRMate.Domain.Deals;
using CTRMate.Domain.Risk;

namespace CTRMate.Application.Tests.Risk;

public class MtmServiceTests
{
    private sealed class FakeMtm : IMtmRepository
    {
        public List<MtmResult> Results { get; } = [];

        public Task<IReadOnlyList<MtmResult>> GetAsync(DateOnly valuationDate, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<MtmResult>>(Results.Where(r => r.ValuationDate == valuationDate).ToList());

        public Task<IReadOnlyList<MtmResult>> GetPreviousAsync(DateOnly valuationDate, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<MtmResult>>(Results
                .Where(r => r.ValuationDate < valuationDate)
                .GroupBy(r => (r.DealId, r.DeliveryMonth))
                .Select(g => g.MaxBy(r => r.ValuationDate)!)
                .ToList());

        public Task<IReadOnlyList<DateOnly>> GetValuationDatesAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<DateOnly>>(Results.Select(r => r.ValuationDate).Distinct().OrderDescending().ToList());

        public Task ReplaceAsync(DateOnly valuationDate, IReadOnlyList<MtmResult> results, CancellationToken ct)
        {
            Results.RemoveAll(r => r.ValuationDate == valuationDate);
            Results.AddRange(results);
            return Task.CompletedTask;
        }
    }

    private static readonly DateOnly Day1 = new(2027, 2, 10);
    private static readonly DateOnly Day2 = new(2027, 2, 11);
    private static readonly DateOnly Day3 = new(2027, 2, 12);
    private static readonly DateOnly March = new(2027, 3, 1);
    private static readonly DateOnly April = new(2027, 4, 1);

    private readonly FakeDeals _deals = new();
    private readonly FakeCurves _curves = new();
    private readonly FakeMtm _mtm = new();
    private readonly MtmService _service;

    public MtmServiceTests()
    {
        _service = new MtmService(_deals, _curves, _mtm, new FakeMasterData());

        var deal = Deal.Create("CTM-000001", new DateOnly(2027, 2, 1), 1, 1, 1, BuySell.Buy, DealType.Physical, 50m, 100m,
            March, April, "u", DateTimeOffset.UnixEpoch);
        deal.Validate("u", DateTimeOffset.UnixEpoch);
        _deals.Add(deal);

        _curves.Points.AddRange(
        [
            new CurvePoint(Day1, 1, 1, March, 55m),
            new CurvePoint(Day1, 1, 1, April, 52m),
            new CurvePoint(Day2, 1, 1, March, 57m),
            new CurvePoint(Day2, 1, 1, April, 51m),
        ]);
    }

    [Fact]
    public async Task First_run_stores_results_with_zero_daily_pnl()
    {
        var run = await _service.RunAsync(Day1, CancellationToken.None);

        run.Valued.Should().Be(2);
        run.Skipped.Should().Be(0);
        run.TotalMtm.Should().Be(700m);
        run.TotalDailyPnl.Should().Be(0m);
        _mtm.Results.Should().OnlyContain(r => r.DailyPnl == 0m);
    }

    [Fact]
    public async Task Next_date_daily_pnl_is_the_change_per_leg()
    {
        await _service.RunAsync(Day1, CancellationToken.None);

        var run = await _service.RunAsync(Day2, CancellationToken.None);

        run.TotalMtm.Should().Be(800m);
        run.TotalDailyPnl.Should().Be(100m);
        var report = await _service.GetAsync(Day2, CancellationToken.None);
        report.Rows.Select(r => (r.DeliveryMonth, r.Mtm, r.DailyPnl)).Should().Equal((March, 700m, 200m), (April, 100m, -100m));
    }

    [Fact]
    public async Task Running_the_same_date_again_replaces_its_results()
    {
        await _service.RunAsync(Day1, CancellationToken.None);
        await _service.RunAsync(Day1, CancellationToken.None);

        _mtm.Results.Should().HaveCount(2);
    }

    [Fact]
    public async Task Date_without_a_new_curve_uses_the_previous_curve_and_pnl_is_zero()
    {
        await _service.RunAsync(Day2, CancellationToken.None);

        var run = await _service.RunAsync(Day3, CancellationToken.None);

        run.TotalMtm.Should().Be(800m);
        run.TotalDailyPnl.Should().Be(0m);
    }

    [Fact]
    public async Task Legs_without_a_curve_are_skipped_with_the_deal_number()
    {
        _curves.Points.RemoveAll(p => p.DeliveryMonth == April);

        var run = await _service.RunAsync(Day1, CancellationToken.None);

        run.Valued.Should().Be(1);
        run.SkippedLegs.Should().ContainSingle().Which.Should().Be(new MtmSkipDto("CTM-000001", April, Domain.Risk.MtmCalculator.NoCurveReason));
    }

    [Fact]
    public async Task Report_defaults_to_the_latest_date_and_totals_by_commodity()
    {
        await _service.RunAsync(Day1, CancellationToken.None);
        await _service.RunAsync(Day2, CancellationToken.None);

        var report = await _service.GetAsync(null, CancellationToken.None);

        report.ValuationDate.Should().Be(Day2);
        report.AvailableDates.Should().Equal(Day2, Day1);
        report.Rows.Should().OnlyContain(r => r.DealNo == "CTM-000001" && r.Commodity == "PWR" && r.Location == "NORTH-PWR");
        report.Totals.Should().ContainSingle().Which.Should().Be(new MtmTotalDto("PWR", "USD", 800m, 100m));
    }

    [Fact]
    public async Task Report_without_any_run_is_empty()
    {
        var report = await _service.GetAsync(null, CancellationToken.None);

        report.ValuationDate.Should().BeNull();
        report.Rows.Should().BeEmpty();
    }
}
