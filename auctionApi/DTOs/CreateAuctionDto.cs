namespace AuctionApi.DTOs;

public record CreateAuctionDto(string Name, DateTimeOffset EndTime);
