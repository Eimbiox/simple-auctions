namespace AuctionApi.Models;

public record Auction(int Id, string Name, string Description, decimal StartPrice, string Category,
    int DurationDays, DateTimeOffset? StartTime, DateTimeOffset? EndTime, DateTimeOffset? CancelledAt, int SellerId);
