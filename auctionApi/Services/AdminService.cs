using AuctionApi.Models;
using AuctionApi.Repositories.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace AuctionApi.Services;

public class AdminService
{
    public IAdminRepository Repo {get; private set;} 

    public IPasswordHasher<Admin> Hasher {get; private set;} 

    public AdminService(IAdminRepository repository, IPasswordHasher<Admin> hasher)
    {
        Repo = repository;
        Hasher = hasher;
    }

    public async Task<Admin?> LoginAsAdminAsync(string email, string password)
    {
        return await Repo.GetAdminByEmailAsync(email);
    }

}