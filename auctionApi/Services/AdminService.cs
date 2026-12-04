using AuctionApi.Models;
using AuctionApi.Repositories.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace AuctionApi.Services;

public class AdminService
{
    private IAdminRepository _repo {get; set;}

    private IPasswordHasher<Admin> _hasher {get; set;}

    public AdminService(IAdminRepository repository, IPasswordHasher<Admin> hasher)
    {
        _repo = repository;
        _hasher = hasher;
    }

    public async Task<Admin?> LoginAsAdminAsync(string email, string password)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            return null;
        }

        var admin =  await _repo.GetAdminByEmailAsync(email);
        if (admin == null)
        {
            return null;
        }

        if (_hasher.VerifyHashedPassword(admin, admin.PasswordHash, password) == PasswordVerificationResult.Failed)
        {
            return null;
        }

        return admin;
    }

}