using AuctionApi.Models;

namespace AuctionApi.Rules;

// Allt budreglerna behöver veta för att avgöra om ett bud är tillåtet.
// HighestBid och HighestBidderId är null om auktionen ännu saknar bud.
public record BidContext(Auction Auction, int BuyerId, decimal Amount, DateTimeOffset Now, decimal? HighestBid,
    int? HighestBidderId = null);

public enum BidErrorKind
{
    InvalidAmount,
    TooLow,
    NotOngoing,
    OwnAuction,
    AlreadyHighestBidder
}

public record BidError(BidErrorKind Kind, string Message);
