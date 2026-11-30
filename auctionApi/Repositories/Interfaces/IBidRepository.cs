using AuctionApi.Models;

namespace AuctionApi.Repositories.Interfaces;

public interface IBidRepository
{
    Task<List<Bid>> GetByAuction(int auctionId);
    Task<(Bid? Bid, string? Error, bool Found)> Create(int auctionId, decimal amount, int buyerId);
}
