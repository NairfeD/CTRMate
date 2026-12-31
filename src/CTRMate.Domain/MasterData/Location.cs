using CTRMate.Domain.Common;

namespace CTRMate.Domain.MasterData;

/// <summary>A delivery location (hub) for one commodity.</summary>
public sealed class Location
{
    private Location()
    {
        Code = string.Empty;
        Name = string.Empty;
    }

    public Location(string code, string name, int commodityId)
    {
        Code = Guard.NotBlank(code, nameof(code));
        Name = Guard.NotBlank(name, nameof(name));
        CommodityId = commodityId;
    }

    public int Id { get; private set; }

    public string Code { get; private set; }

    public string Name { get; private set; }

    public int CommodityId { get; private set; }
}
