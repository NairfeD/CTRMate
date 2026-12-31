using CTRMate.Domain.Common;

namespace CTRMate.Domain.MasterData;

/// <summary>A traded commodity, for example Power (PWR) in MWh or Natural Gas (NG) in MMBtu.</summary>
public sealed class Commodity
{
    private Commodity()
    {
        Code = string.Empty;
        Name = string.Empty;
        Unit = string.Empty;
        Currency = string.Empty;
    }

    public Commodity(string code, string name, string unit, string currency)
    {
        Code = Guard.NotBlank(code, nameof(code));
        Name = Guard.NotBlank(name, nameof(name));
        Unit = Guard.NotBlank(unit, nameof(unit));
        Currency = Guard.NotBlank(currency, nameof(currency));
    }

    public int Id { get; private set; }

    public string Code { get; private set; }

    public string Name { get; private set; }

    public string Unit { get; private set; }

    public string Currency { get; private set; }
}
