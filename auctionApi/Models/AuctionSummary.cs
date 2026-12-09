namespace AuctionApi.Models;

// En auktion med budstatistik, för listningen.
public record AuctionSummary(Auction Auction, decimal? HighestBid, int BidCount);