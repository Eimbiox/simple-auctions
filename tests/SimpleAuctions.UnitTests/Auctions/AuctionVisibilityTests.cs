using AuctionApi.Rules;

namespace SimpleAuctions.UnitTests.Auctions;

// Ansvarig: Nikolai
public class AuctionVisibilityTests
{
    [Theory]
    [InlineData(AuctionStatus.NotStarted, false, false)]
    [InlineData(AuctionStatus.Cancelled, false, false)]
    [InlineData(AuctionStatus.Ongoing, false, true)]
    [InlineData(AuctionStatus.Ended, false, true)]
    [InlineData(AuctionStatus.NotStarted, true, true)]
    [InlineData(AuctionStatus.Cancelled, true, true)]
    [InlineData(AuctionStatus.Ongoing, true, true)]
    [InlineData(AuctionStatus.Ended, true, true)]
    public void CanView_ReturnsExpected(AuctionStatus status, bool isSellerOrAdmin, bool expected)
    {
        Assert.Equal(expected, AuctionRules.CanView(status, isSellerOrAdmin));
    }

    [Theory]
    [InlineData(AuctionStatus.Ended, true, true)]
    [InlineData(AuctionStatus.Ended, false, false)]
    [InlineData(AuctionStatus.Ongoing, true, false)]
    [InlineData(AuctionStatus.NotStarted, true, false)]
    [InlineData(AuctionStatus.Cancelled, true, false)]
    public void CanSeeWinner_ReturnsExpected(AuctionStatus status, bool isSellerOrAdmin, bool expected)
    {
        Assert.Equal(expected, AuctionRules.CanSeeWinner(status, isSellerOrAdmin));
    }
}