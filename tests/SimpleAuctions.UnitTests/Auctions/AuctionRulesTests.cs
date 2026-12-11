using AuctionApi.Models;
using AuctionApi.Rules;

namespace SimpleAuctions.UnitTests.Auctions;

// Ansvarig: Eimantas
public class AuctionRulesTests
{
    [Fact]
    public void GetStatus_ReturnsNotStarted_WhenAuctionIsNotStarted()
    {
        //Arrange

        var auction = new Auction(1, "Mobil", "Begagnad", 100, "Mobiler", 3, null, null, null, 2);

        //Act

        var result = AuctionRules.GetStatus(auction, DateTimeOffset.UtcNow);

        //Assert

        Assert.Equal(AuctionStatus.NotStarted, result);
    }

    [Fact]
    public void GetStatus_ReturnsOngoing_WhenAuctionHasStartedButNotEnded()
    {
        //Arrange

        var now = DateTimeOffset.UtcNow;
        var auction = new Auction(1, "Mobil", "Begagnad", 100, "Mobiler", 3, now.AddDays(-1), now.AddDays(1), null, 2);

        //Act

        var result = AuctionRules.GetStatus(auction, now);

        //Assert

        Assert.Equal(AuctionStatus.Ongoing, result);
    }

    [Fact]
    public void GetStatus_ReturnsEnded_WhenEndTimeHasPassed()
    {
        //Arrange

        var now = DateTimeOffset.UtcNow;
        var auction = new Auction(1, "Mobil", "Begagnad", 100, "Mobiler", 3, now.AddDays(-3), now.AddDays(-1), null, 2);

        //Act

        var result = AuctionRules.GetStatus(auction, now);

        //Assert

        Assert.Equal(AuctionStatus.Ended, result);
    }

    [Fact]
    public void GetStatus_ReturnsEnded_WhenNowIsExactlyEndTime()
    {
        //Arrange

        var now = DateTimeOffset.UtcNow;
        var auction = new Auction(1, "Mobil", "Begagnad", 100, "Mobiler", 3, now.AddDays(-3), now, null, 2);

        //Act

        var result = AuctionRules.GetStatus(auction, now);

        //Assert

        Assert.Equal(AuctionStatus.Ended, result);
    }

    [Fact]
    public void GetStatus_ReturnsCancelled_WhenAuctionIsCancelled()
    {
        //Arrange

        var now = DateTimeOffset.UtcNow;
        var auction = new Auction(1, "Mobil", "Begagnad", 100, "Mobiler", 3, now.AddDays(-1), now.AddDays(1), now, 2);

        //Act

        var result = AuctionRules.GetStatus(auction, now);

        //Assert

        Assert.Equal(AuctionStatus.Cancelled, result);
    }
}
