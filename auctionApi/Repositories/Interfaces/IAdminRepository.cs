using AuctionApi.Models;

namespace AuctionApi.Repositories.Interfaces;

public interface IAdminRepository
{
    Task<Admin?> GetAdminByEmailAsync(string email);
}
