using AuctionApi.Models;
using AuctionApi.Repositories.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace AuctionApi.Services;

public class AdminService
{
    private IAdminRepository _repo {get; set;}

    private IPasswordHasher<Admin> _hasher {get; set;}

    private IAuctionRepository _auctionRepo {get; set;}

    public AdminService(IAdminRepository repository, IPasswordHasher<Admin> hasher, IAuctionRepository auctionRepo)
    {
        _repo = repository;
        _hasher = hasher;
        _auctionRepo = auctionRepo;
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

    public async Task<CancelAuctionResult> CancelAuctionAsync(int id)
    {
        var auction = await _auctionRepo.GetByIdAsync(id);

        if (auction == null)
        {
            return CancelAuctionResult.NotFound;
        }

        if (auction.CancelledAt != null)
        {
            return CancelAuctionResult.AlreadyCancelled;
        }

        if (auction.EndTime <= DateTimeOffset.UtcNow)
        {
            return CancelAuctionResult.Ended;
        }

        await _auctionRepo.CancelAsync(id);
        return CancelAuctionResult.Cancelled;
    }

}