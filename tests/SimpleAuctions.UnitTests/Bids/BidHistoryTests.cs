using AuctionApi.DTOs;
using AuctionApi.Models;
using AuctionApi.Rules;

namespace SimpleAuctions.UnitTests.Bids;

public class BidHistoryTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 11, 12, 0, 0, TimeSpan.Zero);

    private static Bid Bid(int id, decimal amount, int buyerId) => new(id, amount, Now, buyerId, AuctionId: 1);

    [Fact]
    public void ToItems_MarksOnlyTheViewersOwnBidsAsMine()
    {
        var bids = new[] { Bid(1, 140, buyerId: 5), Bid(2, 120, buyerId: 7), Bid(3, 100, buyerId: 5) };

        var items = BidHistory.ToItems(bids, viewerId: 5);

        Assert.Equal(new[] { true, false, true }, items.Select(i => i.IsMine));
    }

    [Fact]
    public void ToItems_MarksNoBidAsMine_WhenViewerIsNotLoggedIn()
    {
        var items = BidHistory.ToItems([Bid(1, 120, buyerId: 5)], viewerId: null);

        Assert.All(items, i => Assert.False(i.IsMine));
    }

    [Fact]
    public void ToItems_KeepsAmountTimeAndOrder()
    {
        var items = BidHistory.ToItems([Bid(1, 140, 5), Bid(2, 120, 7)], viewerId: null);

        Assert.Equal(new[] { 140m, 120m }, items.Select(i => i.Amount));
        Assert.All(items, i => Assert.Equal(Now, i.Time));
    }

    // Skydd mot att någon senare lägger till budgivarens id i svaret igen.
    [Fact]
    public void BidHistoryItemDto_HasNoBuyerIdentity()
    {
        var names = typeof(BidHistoryItemDto).GetProperties().Select(p => p.Name);

        Assert.DoesNotContain(names, n => n.Contains("Buyer", StringComparison.OrdinalIgnoreCase));
    }
}