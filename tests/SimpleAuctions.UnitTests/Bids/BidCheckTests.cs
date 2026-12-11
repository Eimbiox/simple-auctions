using AuctionApi.Models;
using AuctionApi.Rules;

namespace SimpleAuctions.UnitTests.Bids;

// Ansvarig: Ibuzor
// Regler: docs/rules.md, avsnittet "Bud". Fynd 2 och 4 i docs/utforskande-ibuzor.md.
public class BidCheckTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);
    private const int SellerId = 1;
    private const int BuyerId = 2;

    // Pågående auktion: startpris 100 kr, startade för en timme sedan, slutar om en timme.
    private static Auction OngoingAuction(
        DateTimeOffset? startTime = null,
        DateTimeOffset? endTime = null,
        DateTimeOffset? cancelledAt = null) =>
        new(1, "Kamera", "Canon EOS", 100m, "Kameror", 7,
            startTime ?? Now.AddHours(-1), endTime ?? Now.AddHours(1), cancelledAt, SellerId);

    private static BidContext Bid(Auction auction, decimal amount, decimal? highestBid = null, int buyerId = BuyerId,
        int? highestBidderId = null) =>
        new(auction, buyerId, amount, Now, highestBid, highestBidderId);

    // --- Eget bud (fynd 2, utforskande fall 2) ---

    [Fact]
    public void Check_ReturnsOwnAuction_WhenSellerBidsOnOwnAuction()
    {
        var error = BidRules.Check(Bid(OngoingAuction(), 120m, buyerId: SellerId));

        Assert.NotNull(error);
        Assert.Equal(BidErrorKind.OwnAuction, error.Kind);
    }

    // --- Bara pågående auktioner (fynd 4) ---

    [Fact]
    public void Check_ReturnsNotOngoing_WhenAuctionHasNotBeenStarted()
    {
        var auction = new Auction(1, "Kamera", "Canon EOS", 100m, "Kameror", 7, null, null, null, SellerId);

        var error = BidRules.Check(Bid(auction, 120m));

        Assert.NotNull(error);
        Assert.Equal(BidErrorKind.NotOngoing, error.Kind);
    }

    [Fact]
    public void Check_ReturnsNotOngoing_WhenStartTimeIsInTheFuture()
    {
        var auction = OngoingAuction(startTime: Now.AddMinutes(1), endTime: Now.AddDays(1));

        var error = BidRules.Check(Bid(auction, 120m));

        Assert.NotNull(error);
        Assert.Equal(BidErrorKind.NotOngoing, error.Kind);
    }

    // Sluttiden är exklusiv: ett bud exakt på sluttiden nekas (rules.md).
    [Fact]
    public void Check_ReturnsNotOngoing_WhenBidArrivesExactlyAtEndTime()
    {
        var auction = OngoingAuction(endTime: Now);

        var error = BidRules.Check(Bid(auction, 120m));

        Assert.NotNull(error);
        Assert.Equal(BidErrorKind.NotOngoing, error.Kind);
    }

    [Fact]
    public void Check_ReturnsNotOngoing_WhenAuctionHasEnded()
    {
        var auction = OngoingAuction(startTime: Now.AddDays(-2), endTime: Now.AddHours(-1));

        var error = BidRules.Check(Bid(auction, 120m));

        Assert.NotNull(error);
        Assert.Equal(BidErrorKind.NotOngoing, error.Kind);
    }

    [Fact]
    public void Check_ReturnsNotOngoing_WhenAuctionIsCancelled()
    {
        var auction = OngoingAuction(cancelledAt: Now.AddMinutes(-10));

        var error = BidRules.Check(Bid(auction, 120m));

        Assert.NotNull(error);
        Assert.Equal(BidErrorKind.NotOngoing, error.Kind);
    }

    [Fact]
    public void Check_ReturnsNull_WhenBidArrivesOneTickBeforeEndTime()
    {
        var auction = OngoingAuction(endTime: Now.AddTicks(1));

        var error = BidRules.Check(Bid(auction, 120m));

        Assert.Null(error);
    }

    // --- Första budet: minst startpriset ---

    [Theory]
    [InlineData(99.99)]
    [InlineData(50)]
    public void Check_ReturnsTooLow_WhenFirstBidIsBelowStartPrice(decimal amount)
    {
        var error = BidRules.Check(Bid(OngoingAuction(), amount, highestBid: null));

        Assert.NotNull(error);
        Assert.Equal(BidErrorKind.TooLow, error.Kind);
    }

    [Theory]
    [InlineData(100)]
    [InlineData(100.01)]
    public void Check_ReturnsNull_WhenFirstBidIsAtOrAboveStartPrice(decimal amount)
    {
        var error = BidRules.Check(Bid(OngoingAuction(), amount, highestBid: null));

        Assert.Null(error);
    }

    // --- Följande bud: minst 20 kr över högsta budet ---

    [Theory]
    [InlineData(100)]
    [InlineData(119.99)]
    public void Check_ReturnsTooLow_WhenRaiseIsLessThanTwentyKronor(decimal amount)
    {
        var error = BidRules.Check(Bid(OngoingAuction(), amount, highestBid: 100m));

        Assert.NotNull(error);
        Assert.Equal(BidErrorKind.TooLow, error.Kind);
    }

    [Theory]
    [InlineData(120)]
    [InlineData(120.01)]
    [InlineData(500)]
    public void Check_ReturnsNull_WhenRaiseIsAtLeastTwentyKronor(decimal amount)
    {
        var error = BidRules.Check(Bid(OngoingAuction(), amount, highestBid: 100m));

        Assert.Null(error);
    }

    // --- Beloppsreglerna från förra varvet gäller även i Check ---

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(1000000.01)]
    [InlineData(120.005)]
    public void Check_ReturnsInvalidAmount_WhenAmountBreaksAmountRules(decimal amount)
    {
        var error = BidRules.Check(Bid(OngoingAuction(), amount, highestBid: 100m));

        Assert.NotNull(error);
        Assert.Equal(BidErrorKind.InvalidAmount, error.Kind);
    }

    // --- Redan högsta budgivare (fynd 1, utforskande fall 1) ---

    [Fact]
    public void Check_ReturnsAlreadyHighestBidder_WhenBuyerHoldsTheHighestBid()
    {
        var error = BidRules.Check(Bid(OngoingAuction(), 140m, highestBid: 120m, highestBidderId: BuyerId));

        Assert.NotNull(error);
        Assert.Equal(BidErrorKind.AlreadyHighestBidder, error.Kind);
    }

    // Gäller även om beloppet i sig vore för lågt: "du leder redan" är det mest hjälpsamma svaret.
    [Fact]
    public void Check_ReturnsAlreadyHighestBidder_WhenBuyerHoldsTheHighestBidAndAmountIsTooLow()
    {
        var error = BidRules.Check(Bid(OngoingAuction(), 125m, highestBid: 120m, highestBidderId: BuyerId));

        Assert.NotNull(error);
        Assert.Equal(BidErrorKind.AlreadyHighestBidder, error.Kind);
    }

    [Fact]
    public void Check_ReturnsNull_WhenSomeoneElseHoldsTheHighestBid()
    {
        const int otherBuyerId = 3;

        var error = BidRules.Check(Bid(OngoingAuction(), 140m, highestBid: 120m, highestBidderId: otherBuyerId));

        Assert.Null(error);
    }
}
