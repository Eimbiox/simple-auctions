using AuctionApi.Models;

namespace AuctionApi.Repositories.Interfaces;

public interface IAuctionRepository
{
    Task<Auction?> GetByIdAsync(int id);
    Task<Auction> CreateAsync(string name, string description, decimal startPrice,
    string category, int durationDays, int sellerId);
    Task<bool> StartAsync(int id, DateTimeOffset startTime, DateTimeOffset endTime);
    Task CancelAsync(int id);
    Task<List<AuctionSummary>> GetSummariesAsync();
    Task<List<Auction>> GetAllAuctionsBySellerIdAsync(int id);
    Task<List<Auction>> GetAuctionsByBuyerIdAsync(int buyerId);
}
