using CTRMate.Application.Deals;
using CTRMate.Domain.Deals;

namespace CTRMate.Application.Tests.Deals;

public class DealServiceTests
{
    private readonly FakeDeals _deals = new();
    private readonly FakeMasterData _masterData = new();
    private readonly FakeClock _clock = new();
    private readonly DealService _service;

    public DealServiceTests() => _service = new DealService(_deals, _masterData, new FakeUser(), _clock);

    private static DealInput Input(
        int counterpartyId = 1,
        int commodityId = 1,
        int locationId = 1,
        decimal volume = 100m,
        decimal price = 50m) =>
        new(
            new DateOnly(2027, 1, 15),
            counterpartyId,
            commodityId,
            locationId,
            BuySell.Buy,
            DealType.Physical,
            price,
            volume,
            new DateOnly(2027, 2, 1),
            new DateOnly(2027, 4, 1));

    private async Task<DealDetailDto> CreateDraftAsync()
    {
        var result = await _service.CreateAsync(Input(), CancellationToken.None);
        return result.Value!;
    }

    [Fact]
    public async Task Create_saves_a_draft_with_legs_user_time_and_audit()
    {
        var result = await _service.CreateAsync(Input(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        var deal = result.Value!;
        deal.DealNo.Should().Be("CTM-000001");
        deal.Status.Should().Be(DealStatus.Draft);
        deal.Legs.Should().HaveCount(3);
        deal.CreatedBy.Should().Be("demo-user");
        deal.CreatedAt.Should().Be(_clock.UtcNow);
        deal.Audits.Should().ContainSingle(a => a.Action == DealAuditAction.Created);
        deal.AllowedTransitions.Should().BeEquivalentTo([DealStatus.Validated, DealStatus.Cancelled]);
        _deals.Saves.Should().Be(1);
    }

    [Fact]
    public async Task Create_rejects_unknown_references_with_field_errors()
    {
        var result = await _service.CreateAsync(Input(counterpartyId: 99, commodityId: 99, locationId: 99), CancellationToken.None);

        result.Error!.Kind.Should().Be(ErrorKind.Validation);
        result.Error.Fields!.Keys.Should().BeEquivalentTo(["CounterpartyId", "CommodityId", "LocationId"]);
        _deals.Deals.Should().BeEmpty();
    }

    [Fact]
    public async Task Create_rejects_inactive_counterparty()
    {
        var result = await _service.CreateAsync(Input(counterpartyId: 2), CancellationToken.None);

        result.Error!.Fields!["CounterpartyId"].Should().ContainSingle("Counterparty is not active.");
    }

    [Fact]
    public async Task Create_rejects_location_of_another_commodity()
    {
        var result = await _service.CreateAsync(Input(commodityId: 1, locationId: 2), CancellationToken.None);

        result.Error!.Fields!["LocationId"].Should().ContainSingle("Location does not belong to the selected commodity.");
    }

    [Fact]
    public async Task Create_rejects_zero_volume_and_saves_nothing()
    {
        var result = await _service.CreateAsync(Input(volume: 0m), CancellationToken.None);

        result.Error!.Kind.Should().Be(ErrorKind.Validation);
        result.Error.Message.Should().Be("Volume must be greater than zero.");
        _deals.Saves.Should().Be(0);
    }

    [Fact]
    public async Task Validate_then_confirm_records_user_and_note()
    {
        var draft = await CreateDraftAsync();
        _clock.UtcNow = _clock.UtcNow.AddHours(1);

        await _service.ValidateAsync(draft.Id, "limits ok", CancellationToken.None);
        var confirmed = await _service.ConfirmAsync(draft.Id, null, CancellationToken.None);

        confirmed.Value!.Status.Should().Be(DealStatus.Confirmed);
        confirmed.Value.AllowedTransitions.Should().BeEmpty();
        var validated = confirmed.Value.Audits.Single(a => a.NewStatus == DealStatus.Validated);
        validated.Note.Should().Be("limits ok");
        validated.ChangedBy.Should().Be("demo-user");
        validated.ChangedAt.Should().Be(_clock.UtcNow);
    }

    [Fact]
    public async Task Illegal_transition_is_a_conflict()
    {
        var draft = await CreateDraftAsync();
        await _service.CancelAsync(draft.Id, null, CancellationToken.None);

        var result = await _service.ValidateAsync(draft.Id, null, CancellationToken.None);

        result.Error!.Kind.Should().Be(ErrorKind.Conflict);
        result.Error.Message.Should().Be("A Cancelled deal cannot be moved to Validated.");
    }

    [Fact]
    public async Task Confirming_a_draft_is_a_conflict()
    {
        var draft = await CreateDraftAsync();

        var result = await _service.ConfirmAsync(draft.Id, null, CancellationToken.None);

        result.Error!.Kind.Should().Be(ErrorKind.Conflict);
    }

    [Fact]
    public async Task Transition_on_missing_deal_is_not_found()
    {
        var result = await _service.ValidateAsync(42, null, CancellationToken.None);

        result.Error!.Kind.Should().Be(ErrorKind.NotFound);
    }

    [Fact]
    public async Task Edit_of_a_validated_deal_is_a_conflict()
    {
        var draft = await CreateDraftAsync();
        await _service.ValidateAsync(draft.Id, null, CancellationToken.None);

        var result = await _service.EditAsync(draft.Id, Input(price: 1m), CancellationToken.None);

        result.Error!.Kind.Should().Be(ErrorKind.Conflict);
    }

    [Fact]
    public async Task Edit_of_a_draft_updates_terms()
    {
        var draft = await CreateDraftAsync();

        var result = await _service.EditAsync(draft.Id, Input(price: -2m, volume: 10m), CancellationToken.None);

        result.Value!.Price.Should().Be(-2m);
        result.Value.Legs.Should().OnlyContain(l => l.Volume == 10m);
        result.Value.Audits.Should().Contain(a => a.Action == DealAuditAction.Edited);
    }

    [Fact]
    public async Task Concurrency_failure_on_save_is_a_conflict()
    {
        var draft = await CreateDraftAsync();
        _deals.FailWithConcurrency = true;

        var result = await _service.ValidateAsync(draft.Id, null, CancellationToken.None);

        result.Error!.Kind.Should().Be(ErrorKind.Conflict);
    }

    [Fact]
    public async Task List_filters_by_status_and_commodity_code()
    {
        await CreateDraftAsync();
        var second = await CreateDraftAsync();
        await _service.ValidateAsync(second.Id, null, CancellationToken.None);

        (await _service.ListAsync(DealStatus.Validated, "pwr", CancellationToken.None)).Should().ContainSingle();
        (await _service.ListAsync(null, "NG", CancellationToken.None)).Should().BeEmpty();
        (await _service.ListAsync(null, "XYZ", CancellationToken.None)).Should().BeEmpty();
        (await _service.ListAsync(null, null, CancellationToken.None)).Should().HaveCount(2);
    }
}
