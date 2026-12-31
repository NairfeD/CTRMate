using CTRMate.Application.Curves;
using CTRMate.Application.Tests.Deals;

namespace CTRMate.Application.Tests.Curves;

public class CurveCsvParserTests
{
    private readonly FakeMasterData _md = new();

    private const string Header = "CurveDate,Commodity,Location,DeliveryMonth,Price";

    private CurveParseResult Parse(params string[] lines) =>
        CurveCsvParser.Parse(string.Join("\n", lines), _md.Commodities, _md.Locations);

    [Fact]
    public void Valid_file_returns_points_on_the_first_day_of_the_month()
    {
        var result = Parse(Header, "2027-01-15,PWR,NORTH-PWR,2027-02,55.25", "2027-01-15,NG,GULF-GAS,2027-02,3.18");

        result.Errors.Should().BeEmpty();
        result.Points.Should().HaveCount(2);
        var first = result.Points[0];
        first.CurveDate.Should().Be(new DateOnly(2027, 1, 15));
        first.CommodityId.Should().Be(1);
        first.LocationId.Should().Be(1);
        first.DeliveryMonth.Should().Be(new DateOnly(2027, 2, 1));
        first.Price.Should().Be(55.25m);
    }

    [Fact]
    public void Negative_prices_are_allowed()
    {
        var result = Parse(Header, "2027-01-15,PWR,NORTH-PWR,2027-04,-12.5");

        result.Errors.Should().BeEmpty();
        result.Points.Single().Price.Should().Be(-12.5m);
    }

    [Fact]
    public void Codes_are_case_insensitive_and_windows_line_endings_and_bom_are_accepted()
    {
        var result = CurveCsvParser.Parse(
            "\uFEFF" + Header + "\r\n2027-01-15,pwr,north-pwr,2027-02,55\r\n\r\n",
            _md.Commodities,
            _md.Locations);

        result.Errors.Should().BeEmpty();
        result.Points.Should().ContainSingle();
    }

    [Fact]
    public void Every_bad_row_is_reported_with_its_row_number_and_nothing_is_returned()
    {
        var result = Parse(
            Header,
            "2027-01-15,PWR,NORTH-PWR,2027-02,55",
            "2027-13-01,PWR,NORTH-PWR,2027-02,55",
            "2027-01-15,OIL,NORTH-PWR,2027-02,55",
            "2027-01-15,PWR,GULF-GAS,2027-02,55",
            "2027-01-15,PWR,NORTH-PWR,Feb-27,abc",
            "2027-01-15,PWR,NORTH-PWR,2027-02");

        result.Points.Should().BeEmpty();
        result.Errors.Select(e => e.Row).Should().Equal(3, 4, 5, 6, 7);
        result.Errors[0].Message.Should().Contain("CurveDate");
        result.Errors[1].Message.Should().Contain("Commodity 'OIL' does not exist");
        result.Errors[2].Message.Should().Contain("does not belong to commodity");
        result.Errors[3].Message.Should().Contain("DeliveryMonth").And.Contain("Price");
        result.Errors[4].Message.Should().Contain("Expected 5 values but found 4");
    }

    [Fact]
    public void Duplicate_rows_are_rejected()
    {
        var result = Parse(Header, "2027-01-15,PWR,NORTH-PWR,2027-02,55", "2027-01-15,PWR,NORTH-PWR,2027-02,56");

        result.Errors.Should().ContainSingle().Which.Row.Should().Be(3);
    }

    [Fact]
    public void Wrong_header_is_rejected()
    {
        var result = Parse("Date,Commodity,Location,Month,Price", "2027-01-15,PWR,NORTH-PWR,2027-02,55");

        result.Errors.Should().ContainSingle().Which.Message.Should().StartWith("Header must be");
    }

    [Theory]
    [InlineData("")]
    [InlineData(Header)]
    public void Empty_file_or_header_only_is_rejected(string content)
    {
        var result = CurveCsvParser.Parse(content, _md.Commodities, _md.Locations);

        result.Errors.Should().ContainSingle();
        result.Points.Should().BeEmpty();
    }

    [Fact]
    public void Comma_decimal_separator_is_rejected()
    {
        var result = Parse(Header, "2027-01-15,PWR,NORTH-PWR,2027-02,55;25");

        result.Errors.Should().ContainSingle();
    }
}
