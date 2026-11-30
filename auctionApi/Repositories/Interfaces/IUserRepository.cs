using AuctionApi.Models;

namespace AuctionApi.Repositories.Interfaces;

public interface IUserRepository
{
    Task<User?> GetByEmailAsync(string email);
    Task<User?> GetByIdAsync(int id);
    Task<User> CreateAsync(string email, string passwordHash);
}
