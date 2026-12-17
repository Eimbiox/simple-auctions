using AuctionApi.DTOs;
using AuctionApi.Models;

namespace AuctionApi.Rules;

public static class BidHistory
{
   public static List<BidHistoryItemDto> ToItems(IEnumerable<Bid> bids, int? viewerId) =>
    bids.Select(b => new BidHistoryItemDto(b.Amount, b.Time, viewerId is not null && b.BuyerId == viewerId))
        .ToList();
}