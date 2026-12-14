using System.Net.Mail;
using AuctionApi.DTOs;
using AuctionApi.Models;
using AuctionApi.Repositories.Interfaces;
using AuctionApi.Rules;
using Microsoft.AspNetCore.Identity;
using MySqlConnector;

namespace AuctionApi.Services;

public class UserService
{
    private IUserRepository _repo;

    private IPasswordHasher<User> _hasher;

    private IAuctionRepository _auctionRepo;

    private IBidRepository _bidRepo;

    private TimeProvider _time;

    public UserService(IUserRepository repo, IPasswordHasher<User> hasher, IAuctionRepository auctionRepo, IBidRepository bidRepo, TimeProvider time)
    {
        _repo = repo;
        _hasher = hasher;
        _auctionRepo = auctionRepo;
        _bidRepo = bidRepo;
        _time = time;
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
        var auctions = await _auctionRepo.GetAllAuctionsBySellerIdAsync(sellerId);
        // null = säljaren tittar, och säljaren ser alltid vinnaren
        List<MyAuctionDto> myAuctions = await ToAuctionDtosAsync(auctions, null);
        return myAuctions;
    }

    public async Task<List<MyAuctionDto>> GetMyBidsAsync(int buyerId)
    {
        var auctions = await _auctionRepo.GetAuctionsByBuyerIdAsync(buyerId);
        // köparen ser bara vinnaren om det är hen själv
        List<MyAuctionDto> myAuctions = await ToAuctionDtosAsync(auctions, buyerId);
        return myAuctions;
    }

    private async Task<List<MyAuctionDto>> ToAuctionDtosAsync(List<Auction> auctionsList, int? viewerId)
    {
        List<MyAuctionDto> myAuctions = [];
        foreach (var auction in auctionsList)
        {
            var status = AuctionRules.GetStatus(auction, _time.GetUtcNow());

            decimal? highestBid = null;
            int? winnerId = null;

            if (status == AuctionStatus.Ongoing || status == AuctionStatus.Ended)
            {
                var bids = await _bidRepo.GetByAuctionAsync(auction.Id);


                if (bids.Count > 0)
                {
                    highestBid = bids[0].Amount;

                    if (status == AuctionStatus.Ended)
                    {
                        // Visa vinnaren om det är säljaren som tittar,
                        // eller om den som tittar är vinnaren själv.
                        if (viewerId == null || viewerId == bids[0].BuyerId)
                        {
                            winnerId = bids[0].BuyerId;
                        }
                    }
                }
            }

            myAuctions.Add(new MyAuctionDto(
            auction.Id,
            auction.Name,
            auction.Description,
            auction.StartPrice,
            auction.Category,
            auction.DurationDays,
            auction.StartTime,
            auction.EndTime,
            auction.CancelledAt,
            status,
            highestBid,
            winnerId));

        }
        return myAuctions;
    }
}

