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
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            return null;
        }

        var admin =  await Repo.GetAdminByEmailAsync(email);
        if (admin == null)
        {
            return null;
        }
        
        if (Hasher.VerifyHashedPassword(admin, admin.PasswordHash, password) == PasswordVerificationResult.Failed)
        {
            return null;
        }

        return admin;
    }

}