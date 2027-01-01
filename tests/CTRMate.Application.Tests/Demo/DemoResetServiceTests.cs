using CTRMate.Application.Abstractions;
using CTRMate.Application.Risk;
using CTRMate.Application.Tests.Curves;
using CTRMate.Application.Tests.Deals;

namespace CTRMate.Application.Tests.Demo;

public class DemoResetServiceTests
{
    private sealed class FakeDemoData : IDemoData
    {
        public DateOnly? ResetFor { get; private set; }

        public Task<IReadOnlyList<DateOnly>> ResetAsync(DateOnly today, CancellationToken ct)
        {
            ResetFor = today;
            return Task.FromResult<IReadOnlyList<DateOnly>>([today.AddDays(-1), today.AddDays(-3), today.AddDays(-2)]);
        }
    }

    private sealed class NoMtm : IMtmRepository
    {
        public List<DateOnly> Replaced { get; } = [];

        public Task<IReadOnlyList<Domain.Risk.MtmResult>> GetAsync(DateOnly valuationDate, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<Domain.Risk.MtmResult>>([]);

        public Task<IReadOnlyList<Domain.Risk.MtmResult>> GetPreviousAsync(DateOnly valuationDate, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<Domain.Risk.MtmResult>>([]);

        public Task<IReadOnlyList<DateOnly>> GetValuationDatesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<DateOnly>>([]);

        public Task ReplaceAsync(DateOnly valuationDate, IReadOnlyList<Domain.Risk.MtmResult> results, CancellationToken ct)
        {
            Replaced.Add(valuationDate);
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task Reset_reloads_data_then_runs_mtm_for_seed_dates_in_order_and_today()
    {
        var clock = new FakeClock { UtcNow = new DateTimeOffset(2027, 3, 10, 22, 30, 0, TimeSpan.Zero) };
        var demo = new FakeDemoData();
        var mtmRepo = new NoMtm();
        var mtm = new MtmService(new FakeDeals(), new FakeCurves(), mtmRepo, new FakeMasterData());

        var result = await new DemoResetService(demo, mtm, clock).ResetAsync(CancellationToken.None);

        var today = new DateOnly(2027, 3, 10);
        demo.ResetFor.Should().Be(today);
        mtmRepo.Replaced.Should().Equal(today.AddDays(-3), today.AddDays(-2), today.AddDays(-1), today);
        result.MtmRuns.Should().HaveCount(4);
    }
}
