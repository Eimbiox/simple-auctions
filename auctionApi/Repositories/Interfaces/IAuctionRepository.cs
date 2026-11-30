using AuctionApi.Models;

namespace AuctionApi.Repositories.Interfaces;

public interface IAuctionRepository
{
    Task<List<Auction>> GetAll();
    Task<Auction?> GetById(int id);
    Task<Auction> Create(string name, DateTimeOffset endTime, int sellerId);
}
