using AuctionApi.Rules;

namespace AuctionApi.DTOs;

// En auktion i säljarens egen lista (GET /api/users/me/auctions).
// HighestBid visas när auktionen pågår eller är avslutad. WinnerId visas bara när den är avslutad och har bud.
public record MyAuctionDto(
    int Id,
    string Name,
    string Description,
    decimal StartPrice,
    string Category,
    int DurationDays,
    DateTimeOffset? StartTime,
    DateTimeOffset? EndTime,
    DateTimeOffset? CancelledAt,
    AuctionStatus Status,
    decimal? HighestBid,
    int? WinnerId);
