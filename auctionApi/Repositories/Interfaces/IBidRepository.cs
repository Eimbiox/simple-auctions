using AuctionApi.Models;

namespace AuctionApi.Repositories.Interfaces;

public interface IBidRepository
{
    Task<List<Bid>> GetByAuctionAsync(int auctionId);
    Task<(Bid? Bid, string? Error, bool Found)> CreateAsync(int auctionId, decimal amount, int buyerId);
}
