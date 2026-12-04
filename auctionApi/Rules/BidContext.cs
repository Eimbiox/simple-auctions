using AuctionApi.Models;

namespace AuctionApi.Rules;

// Allt budreglerna behöver veta för att avgöra om ett bud är tillåtet.
// HighestBid är null om auktionen ännu saknar bud.
public record BidContext(Auction Auction, int BuyerId, decimal Amount, DateTimeOffset Now, decimal? HighestBid);

public enum BidErrorKind
{
    InvalidAmount,
    TooLow,
    NotOngoing,
    OwnAuction
}

public record BidError(BidErrorKind Kind, string Message);
