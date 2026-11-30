using AuctionApi.Models;

namespace AuctionApi.Repositories.Interfaces;

public interface IUserRepository
{
    Task<User?> GetByEmail(string email);
    Task<User?> GetById(int id);
    Task<User> Create(string email, string passwordHash);
}
