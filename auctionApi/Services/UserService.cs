using System.Net.Mail;
using AuctionApi.DTOs;
using AuctionApi.Models;
using AuctionApi.Repositories.Interfaces;
using Microsoft.AspNetCore.Identity;
using MySqlConnector;

namespace AuctionApi.Services;

public class UserService
{
    private IUserRepository _repo;

    private IPasswordHasher<User> _hasher;

    private IAuctionRepository _auctionRepo;

    private IBidRepository _bidRepo;

    public UserService(IUserRepository repo, IPasswordHasher<User> hasher, IAuctionRepository auctionRepo, IBidRepository bidRepo)
    {
        _repo = repo;
        _hasher = hasher;
        _auctionRepo = auctionRepo;
        _bidRepo = bidRepo;
    }

    public async Task<User?> LogInAsUserAsync(string email, string password)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            return null;
        }

        var user = await _repo.GetByEmailAsync(email);
        if (user == null)
        {
            return null;
        }

        if (_hasher.VerifyHashedPassword(user, user.PasswordHash, password) == PasswordVerificationResult.Failed)
        {
            return null;
        }

        return user;
    }

    public bool IsValidEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email) || email.Length > 254)
        {
            return false;
        }

        if (!MailAddress.TryCreate(email, out var address))
        {
            return false;
        }

        return address.Address == email;
    }

    public bool IsValidPassword(string password)
    {
        if (string.IsNullOrWhiteSpace(password))
        {
            return false;
        }

        if (password.Length > 128 || password.Length < 8)
        {
            return false;
        }

        return true;
    }

    public async Task<User?> RegisterAsync(string email, string password)
    {
        var existing = await _repo.GetByEmailAsync(email);
        if (existing != null)
        {
            return null;
        }

        var hash = _hasher.HashPassword(null!, password);

        try
        {
            return await _repo.CreateAsync(email, hash);
        }
        catch (MySqlException ex) when (ex.Number == 1062)
        {
            // 1062 = "Duplicate entry". Någon hann registrera samma e-post
            // mellan kontrollen ovan och sparandet. Behandla det som "finns redan".
            return null;
        }
    }

    public async Task<List<MyAuctionDto>> GetMyAuctionsAsync(int sellerId)
    {
        return null;
    }

}
