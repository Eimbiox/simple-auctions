using AuctionApi.Models;

namespace AuctionApi.Repositories.Interfaces;

public interface IAuctionRepository
{
    Task<List<Auction>> GetAllAsync();
    Task<Auction?> GetByIdAsync(int id);
    Task<Auction> CreateAsync(string name, DateTimeOffset endTime, int sellerId);
}
