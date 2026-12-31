using CTRMate.Domain.Common;

namespace CTRMate.Domain.MasterData;

/// <summary>The other party of a deal.</summary>
public sealed class Counterparty
{
    private Counterparty()
    {
        Name = string.Empty;
        ShortCode = string.Empty;
    }

    public Counterparty(string name, string shortCode, bool isActive = true)
    {
        Name = Guard.NotBlank(name, nameof(name));
        ShortCode = Guard.NotBlank(shortCode, nameof(shortCode));
        IsActive = isActive;
    }

    public int Id { get; private set; }

    public string Name { get; private set; }

    public string ShortCode { get; private set; }

    public bool IsActive { get; private set; }
}
