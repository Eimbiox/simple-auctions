using AuctionApi.Rules;

namespace SimpleAuctions.UnitTests.Bids;

// Ansvarig: Ibuzor
// Regler: docs/rules.md, avsnittet "Bud".
// Fynd från utforskande test: docs/utforskande-ibuzor.md (fynd 3 och 5).
public class BidTests
{
    // Fynd 5: noll och negativa belopp accepterades (utforskande fall 7).
    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(-0.01)]
    public void Validate_ReturnsError_WhenAmountIsZeroOrNegative(decimal amount)
    {
        var error = BidRules.Validate(amount);

        Assert.NotNull(error);
    }

    // Fynd 3: max 1 000 000 kr saknades (utforskande fall 6).
    [Theory]
    [InlineData(1000000.01)]
    [InlineData(1000001)]
    [InlineData(99999999)]
    public void Validate_ReturnsError_WhenAmountExceedsMaximum(decimal amount)
    {
        var error = BidRules.Validate(amount);

        Assert.NotNull(error);
    }

    // Gränsvärden på den giltiga sidan: lägsta positiva belopp och exakt maxbelopp.
    [Theory]
    [InlineData(0.01)]
    [InlineData(1)]
    [InlineData(120)]
    [InlineData(120.50)]
    [InlineData(1000000)]
    public void Validate_ReturnsNull_WhenAmountIsValid(decimal amount)
    {
        var error = BidRules.Validate(amount);

        Assert.Null(error);
    }

    // Regressionsskydd: fungerade redan (utforskande fall 5), ska fortsätta fungera.
    [Theory]
    [InlineData(120.005)]
    [InlineData(100.001)]
    public void Validate_ReturnsError_WhenAmountHasMoreThanTwoDecimals(decimal amount)
    {
        var error = BidRules.Validate(amount);

        Assert.NotNull(error);
    }

    // Fynd 6: saknat amount tolkades som 0 (utforskande fall 8). Ett saknat belopp ska ge ett eget,
    // tydligt fel ("saknas") och inte det missvisande "måste vara större än noll".
    [Fact]
    public void Validate_ReturnsRequiredError_WhenAmountIsMissing()
    {
        var error = BidRules.Validate(null);

        Assert.Equal("Amount is required.", error);
    }
}
