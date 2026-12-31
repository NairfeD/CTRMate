using CTRMate.Domain.Common;
using CTRMate.Domain.Deals;

namespace CTRMate.Domain.Tests.Deals;

public class DealLifecycleTests
{
    private static readonly DateTimeOffset Later = TestDeals.At.AddHours(2);

    private static void Move(Deal deal, DealStatus target)
    {
        switch (target)
        {
            case DealStatus.Validated:
                deal.Validate("risk-user", Later, "checked");
                break;
            case DealStatus.Confirmed:
                deal.Confirm("risk-user", Later, "checked");
                break;
            case DealStatus.Cancelled:
                deal.Cancel("risk-user", Later, "checked");
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(target));
        }
    }

    [Theory]
    [InlineData(DealStatus.Draft, DealStatus.Validated)]
    [InlineData(DealStatus.Validated, DealStatus.Confirmed)]
    [InlineData(DealStatus.Draft, DealStatus.Cancelled)]
    [InlineData(DealStatus.Validated, DealStatus.Cancelled)]
    public void Allowed_transition_changes_status_and_writes_audit(DealStatus from, DealStatus to)
    {
        var deal = TestDeals.InStatus(from);
        var auditsBefore = deal.Audits.Count;

        Move(deal, to);

        deal.Status.Should().Be(to);
        deal.Audits.Should().HaveCount(auditsBefore + 1);
        var audit = deal.Audits[^1];
        audit.Action.Should().Be(DealAuditAction.StatusChanged);
        audit.OldStatus.Should().Be(from);
        audit.NewStatus.Should().Be(to);
        audit.ChangedBy.Should().Be("risk-user");
        audit.ChangedAt.Should().Be(Later);
        audit.Note.Should().Be("checked");
    }

    [Theory]
    [InlineData(DealStatus.Draft, DealStatus.Confirmed)]
    [InlineData(DealStatus.Validated, DealStatus.Validated)]
    [InlineData(DealStatus.Confirmed, DealStatus.Validated)]
    [InlineData(DealStatus.Confirmed, DealStatus.Confirmed)]
    [InlineData(DealStatus.Confirmed, DealStatus.Cancelled)]
    [InlineData(DealStatus.Cancelled, DealStatus.Validated)]
    [InlineData(DealStatus.Cancelled, DealStatus.Confirmed)]
    [InlineData(DealStatus.Cancelled, DealStatus.Cancelled)]
    public void Forbidden_transition_throws_and_changes_nothing(DealStatus from, DealStatus to)
    {
        var deal = TestDeals.InStatus(from);
        var auditsBefore = deal.Audits.Count;

        var act = () => Move(deal, to);

        act.Should().Throw<InvalidDealTransitionException>()
            .Which.Should().Match<InvalidDealTransitionException>(e => e.From == from && e.To == to);
        deal.Status.Should().Be(from);
        deal.Audits.Should().HaveCount(auditsBefore);
    }

    [Fact]
    public void CanMove_matches_the_lifecycle_table()
    {
        var allowed = new[]
        {
            (DealStatus.Draft, DealStatus.Validated),
            (DealStatus.Validated, DealStatus.Confirmed),
            (DealStatus.Draft, DealStatus.Cancelled),
            (DealStatus.Validated, DealStatus.Cancelled),
        };

        foreach (var from in Enum.GetValues<DealStatus>())
        {
            foreach (var to in Enum.GetValues<DealStatus>())
            {
                Deal.CanMove(from, to).Should().Be(allowed.Contains((from, to)), $"{from} -> {to}");
            }
        }
    }

    [Fact]
    public void Create_writes_a_created_audit_entry()
    {
        var deal = TestDeals.Draft();

        var audit = deal.Audits.Should().ContainSingle().Subject;
        audit.Action.Should().Be(DealAuditAction.Created);
        audit.OldStatus.Should().BeNull();
        audit.NewStatus.Should().Be(DealStatus.Draft);
        audit.ChangedBy.Should().Be("demo-user");
        audit.ChangedAt.Should().Be(TestDeals.At);
    }

    [Fact]
    public void Transition_needs_a_user()
    {
        var deal = TestDeals.Draft();

        var act = () => deal.Validate(" ", Later);

        act.Should().Throw<DomainException>();
        deal.Status.Should().Be(DealStatus.Draft);
    }
}
