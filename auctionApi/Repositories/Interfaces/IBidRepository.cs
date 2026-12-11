using AuctionApi.Models;
using AuctionApi.Rules;

namespace AuctionApi.Repositories.Interfaces;

public interface IBidRepository
{
    Task<List<Bid>> GetByAuctionAsync(int auctionId);
    Task<(Bid? Bid, BidError? Error, bool Found)> CreateAsync(int auctionId, decimal amount, int buyerId);
}
