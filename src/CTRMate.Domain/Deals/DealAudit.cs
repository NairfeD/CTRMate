using CTRMate.Domain.Common;

namespace CTRMate.Domain.Deals;

/// <summary>Append-only record of a change to a deal.</summary>
public sealed class DealAudit
{
    private DealAudit()
    {
        ChangedBy = string.Empty;
    }

    public DealAudit(
        DealAuditAction action,
        DealStatus? oldStatus,
        DealStatus newStatus,
        string changedBy,
        DateTimeOffset changedAt,
        string? note = null)
    {
        Action = action;
        OldStatus = oldStatus;
        NewStatus = newStatus;
        ChangedBy = Guard.NotBlank(changedBy, nameof(changedBy));
        ChangedAt = changedAt;
        Note = note;
    }

    public int Id { get; private set; }

    public int DealId { get; private set; }

    public DealAuditAction Action { get; private set; }

    public DealStatus? OldStatus { get; private set; }

    public DealStatus NewStatus { get; private set; }

    public string ChangedBy { get; private set; }

    public DateTimeOffset ChangedAt { get; private set; }

    public string? Note { get; private set; }
}
