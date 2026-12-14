using AuctionApi.Models;
using AuctionApi.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using MySqlConnector;

namespace SimpleAuctions.IntegrationTests.Users;

// Ansvarig: Eimantas
public class UserIntegrationTests
{
    private readonly IConfiguration configuration;

    public UserIntegrationTests()
    {
        configuration = new ConfigurationBuilder()
            .AddUserSecrets<UserIntegrationTests>()
            .AddEnvironmentVariables()
            .Build();
    }

    [Fact]
    public async Task GetByEmailAsync_ReturnsUser_WhenEmailCorrect()
    {
        //Arrange

        var repo = new UserRepository(configuration);

        //Act

        var user = await repo.GetByEmailAsync("buyer@example.com");

        //Assert

        Assert.NotNull(user);
        Assert.Equal("buyer@example.com", user.Email);

    }

    [Fact]
    public async Task GetByEmailAsync_ReturnsNull_WhenEmailDoesNotExist()
    {
        //Arrange

        var repo = new UserRepository(configuration);

        //Act

        var user = await repo.GetByEmailAsync("doesNotExist@example.com");

        //Assert

        Assert.Null(user);

    }

    [Fact]
    public async Task GetByIdAsync_ReturnsUser_WhenUserWithIdExists()
    {
        //Arrange

        var repo = new UserRepository(configuration);

        //Act

        var user = await repo.GetByIdAsync(1);

        //Assert

        Assert.NotNull(user);
        Assert.Equal(1, user.Id);

    }

    [Fact]
    public async Task GetByIdAsync_ReturnsNull_WhenUserWithIdDoesNotExist()
    {
        //Arrange

        var repo = new UserRepository(configuration);

        //Act

        var user = await repo.GetByIdAsync(-1);

        //Assert

        Assert.Null(user);

    }

    [Fact]
    public async Task CreateAsync_CreatesUser_WhenInfoIsCorrect()
    {
        //Arrange

        var repo = new UserRepository(configuration);
        var hasher = new PasswordHasher<User>();
        var hash = hasher.HashPassword(null!, "User123!");
        var email = $"test-{Guid.NewGuid()}@example.com";
        //Act

        await repo.CreateAsync(email, hash);
        var user = await repo.GetByEmailAsync(email);

        //Assert

        Assert.NotNull(user);
        Assert.Equal(email, user.Email);
        Assert.Equal(hash, user.PasswordHash);
    }

    [Fact]
    public async Task CreateAsync_DoesNotCreateUser_WhenEmailAlreadyExists()
    {
        //Arrange

        var repo = new UserRepository(configuration);
        var hasher = new PasswordHasher<User>();
        var hash = hasher.HashPassword(null!, "User123!");
        var email = $"buyer@example.com";

        //Act + Assert

        await Assert.ThrowsAsync<MySqlException>(() => repo.CreateAsync(email, hash));

    }

    [Fact]
    public async Task GetAllAuctionsBySellerIdAsync_ReturnsAllAuctions_WhenSellerHasAuctions()
    {
        //Arrange

        var auctionRepo = new AuctionRepository(configuration);
        var seller = await CreateUserAsync();
        var createdPhoneAuction = await auctionRepo.CreateAsync("Mobil", "Begagnad", 100, "Mobiler", 3, seller.Id);
        var createdComputerAuction = await auctionRepo.CreateAsync("Dator", "Begagnad", 500, "Datorer", 3, seller.Id);

        //Act

        var auctions = await auctionRepo.GetAllAuctionsBySellerIdAsync(seller.Id);

        //Assert

        Assert.Equal(2, auctions.Count);
        Assert.Contains(auctions, a => a.Id == createdPhoneAuction.Id);
        Assert.Contains(auctions, a => a.Id == createdComputerAuction.Id);
    }

    [Fact]
    public async Task GetAllAuctionsBySellerIdAsync_DoesNotReturnOtherSellersAuctions()
    {
        //Arrange

        var auctionRepo = new AuctionRepository(configuration);
        var sellerA = await CreateUserAsync();
        var sellerB = await CreateUserAsync();
        var auctionFromSellerA = await auctionRepo.CreateAsync("Mobil", "Begagnad", 100, "Mobiler", 3, sellerA.Id);
        var otherSellersAuction = await auctionRepo.CreateAsync("Dator", "Begagnad", 500, "Datorer", 3, sellerB.Id);

        //Act

        var auctions = await auctionRepo.GetAllAuctionsBySellerIdAsync(sellerA.Id);

        //Assert

        Assert.Contains(auctions, a => a.Id == auctionFromSellerA.Id);
        Assert.DoesNotContain(auctions, a => a.Id == otherSellersAuction.Id);
        Assert.All(auctions, a => Assert.Equal(sellerA.Id, a.SellerId));
    }

    [Fact]
    public async Task GetAllAuctionsBySellerIdAsync_ReturnsNotStartedStartedAndCancelledAuctions()
    {
        //Arrange

        var auctionRepo = new AuctionRepository(configuration);
        var seller = await CreateUserAsync();
        var notStarted = await auctionRepo.CreateAsync("Mobil", "Begagnad", 100, "Mobiler", 3, seller.Id);
        var started = await auctionRepo.CreateAsync("Dator", "Begagnad", 500, "Datorer", 3, seller.Id);
        var cancelled = await auctionRepo.CreateAsync("Kamera", "Begagnad", 200, "Kameror", 3, seller.Id);
        await auctionRepo.StartAsync(started.Id, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddDays(3));
        await auctionRepo.CancelAsync(cancelled.Id);

        //Act

        var auctions = await auctionRepo.GetAllAuctionsBySellerIdAsync(seller.Id);

        //Assert

        Assert.Equal(3, auctions.Count);
        Assert.Contains(auctions, a => a.Id == notStarted.Id);
        Assert.Contains(auctions, a => a.Id == started.Id);
        Assert.Contains(auctions, a => a.Id == cancelled.Id);
    }

    [Fact]
    public async Task GetAllAuctionsBySellerIdAsync_ReturnsEmptyList_WhenSellerHasNoAuctions()
    {
        //Arrange

        var auctionRepo = new AuctionRepository(configuration);
        var seller = await CreateUserAsync();

        //Act

        var auctions = await auctionRepo.GetAllAuctionsBySellerIdAsync(seller.Id);

        //Assert

        Assert.Empty(auctions);
    }

    [Fact]
    public async Task GetAuctionsByBuyerIdAsync_ReturnsAuction_WhenBuyerHasBidOnIt()
    {
        //Arrange

        var auctionRepo = new AuctionRepository(configuration);
        var seller = await CreateUserAsync();
        var buyer = await CreateUserAsync();
        var auction = await CreateStartedAuctionAsync(seller.Id);
        await PlaceBidAsync(auction.Id, 150, buyer.Id);

        //Act

        var auctions = await auctionRepo.GetAuctionsByBuyerIdAsync(buyer.Id);

        //Assert

        Assert.Single(auctions);
        Assert.Equal(auction.Id, auctions[0].Id);
    }

    [Fact]
    public async Task GetAuctionsByBuyerIdAsync_DoesNotReturnAuctionsBuyerHasNotBidOn()
    {
        //Arrange

        var auctionRepo = new AuctionRepository(configuration);
        var seller = await CreateUserAsync();
        var buyerA = await CreateUserAsync();
        var buyerB = await CreateUserAsync();
        var auctionWithBidFromA = await CreateStartedAuctionAsync(seller.Id);
        var auctionWithBidFromB = await CreateStartedAuctionAsync(seller.Id);
        await PlaceBidAsync(auctionWithBidFromA.Id, 150, buyerA.Id);
        await PlaceBidAsync(auctionWithBidFromB.Id, 150, buyerB.Id);

        //Act

        var auctions = await auctionRepo.GetAuctionsByBuyerIdAsync(buyerA.Id);

        //Assert

        Assert.Contains(auctions, a => a.Id == auctionWithBidFromA.Id);
        Assert.DoesNotContain(auctions, a => a.Id == auctionWithBidFromB.Id);
    }

    [Fact]
    public async Task GetAuctionsByBuyerIdAsync_ReturnsAuctionOnlyOnce_WhenBuyerHasBidSeveralTimes()
    {
        //Arrange

        var auctionRepo = new AuctionRepository(configuration);
        var seller = await CreateUserAsync();
        var buyerA = await CreateUserAsync();
        var buyerB = await CreateUserAsync();
        var auction = await CreateStartedAuctionAsync(seller.Id);
        // B budar emellan, eftersom man inte får buda när man redan har högsta budet.
        await PlaceBidAsync(auction.Id, 150, buyerA.Id);
        await PlaceBidAsync(auction.Id, 200, buyerB.Id);
        await PlaceBidAsync(auction.Id, 250, buyerA.Id);

        //Act

        var auctions = await auctionRepo.GetAuctionsByBuyerIdAsync(buyerA.Id);

        //Assert

        Assert.Single(auctions);
        Assert.Equal(auction.Id, auctions[0].Id);
    }

    [Fact]
    public async Task GetAuctionsByBuyerIdAsync_ReturnsCancelledAuction_WhenBuyerBidBeforeCancel()
    {
        //Arrange

        var auctionRepo = new AuctionRepository(configuration);
        var seller = await CreateUserAsync();
        var buyer = await CreateUserAsync();
        var auction = await CreateStartedAuctionAsync(seller.Id);
        await PlaceBidAsync(auction.Id, 150, buyer.Id);
        await auctionRepo.CancelAsync(auction.Id);

        //Act

        var auctions = await auctionRepo.GetAuctionsByBuyerIdAsync(buyer.Id);

        //Assert

        var cancelledAuction = Assert.Single(auctions);
        Assert.NotNull(cancelledAuction.CancelledAt);
    }

    [Fact]
    public async Task GetAuctionsByBuyerIdAsync_ReturnsEmptyList_WhenBuyerHasNoBids()
    {
        //Arrange

        var auctionRepo = new AuctionRepository(configuration);
        var buyer = await CreateUserAsync();

        //Act

        var auctions = await auctionRepo.GetAuctionsByBuyerIdAsync(buyer.Id);

        //Assert

        Assert.Empty(auctions);
    }

    private async Task<User> CreateUserAsync()
    {
        var userRepo = new UserRepository(configuration);
        return await userRepo.CreateAsync($"user-{Guid.NewGuid()}@example.com", "not-a-real-hash");
    }

    
    private async Task<Auction> CreateStartedAuctionAsync(int sellerId)
    {
        var auctionRepo = new AuctionRepository(configuration);
        var auction = await auctionRepo.CreateAsync("Mobil", "Begagnad", 100, "Mobiler", 3, sellerId);
        await auctionRepo.StartAsync(auction.Id, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddDays(3));
        return auction;
    }

    
    private async Task PlaceBidAsync(int auctionId, decimal amount, int buyerId)
    {
        var bidRepo = new BidRepository(configuration);
        var (bid, error, found) = await bidRepo.CreateAsync(auctionId, amount, buyerId);
        Assert.True(found);
        Assert.Null(error);
        Assert.NotNull(bid);
    }
}
