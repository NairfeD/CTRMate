namespace CTRMate.Application.MasterData;

public sealed record CounterpartyDto(int Id, string Name, string ShortCode, bool IsActive);

public sealed record CommodityDto(int Id, string Code, string Name, string Unit, string Currency);

public sealed record LocationDto(int Id, string Code, string Name, int CommodityId);
