using AuctionApi.DTOs;
using AuctionApi.Models;

namespace AuctionApi.Rules;

public static class BidHistory
{
    public static List<BidHistoryItemDto> ToItems(IEnumerable<Bid> bids, int? viewerId) =>
        throw new NotImplementedException();
}