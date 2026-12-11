namespace AuctionApi.DTOs;

// Det som visas per auktion i listan. Ingen vinnare enligt rules.md.
public record AuctionListItemDto(int Id, string Name, string Category, decimal CurrentPrice,
    int BidCount, DateTimeOffset EndTime, string Status);