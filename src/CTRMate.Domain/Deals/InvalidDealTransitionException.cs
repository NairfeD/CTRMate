using CTRMate.Domain.Common;

namespace CTRMate.Domain.Deals;

/// <summary>Thrown when the deal lifecycle does not allow a status change.</summary>
public sealed class InvalidDealTransitionException(DealStatus from, DealStatus to)
    : DomainException($"A {from} deal cannot be moved to {to}.")
{
    public DealStatus From { get; } = from;

    public DealStatus To { get; } = to;
}
