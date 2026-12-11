namespace AuctionApi.DTOs;

public record CreateAuctionDto(string Name, string Description, decimal StartPrice, string Category, int DurationDays);
