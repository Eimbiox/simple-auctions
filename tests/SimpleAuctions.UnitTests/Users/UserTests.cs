using NSubstitute;
using AuctionApi.Models;                          
using AuctionApi.Repositories.Interfaces;         
using AuctionApi.Rules;
using AuctionApi.Services;
using Microsoft.AspNetCore.Identity;

namespace SimpleAuctions.UnitTests.Users;

// Ansvarig: Eimantas
public class UserTests
{
    [Fact]
    public async Task LoginAsUserAsync_ReturnsUser_WhenInfoCorrect()
    {
        // Arrange
        var repo = Substitute.For<IUserRepository>();
        var hasher = new PasswordHasher<User>();
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var bidRepo = Substitute.For<IBidRepository>();
        var service = new UserService(repo, hasher, auctionRepo, bidRepo, TimeProvider.System);

        string email = "example@example.com";
        string password = "Example123!";
        var hash = hasher.HashPassword(null!,password);

        var user = new User(1, email, hash);
        repo.GetByEmailAsync(email).Returns(user);

        // Act
        var result = await service.LogInAsUserAsync(email, password);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(email, result.Email);
    }

    [Theory]
    [InlineData("example@example.com", "WrongPassword!")]   // fel lösenord
    [InlineData("wrong@example.com", "Example123!")]        // e-posten finns inte
    [InlineData("", "Example123!")]                         // tom e-post
    [InlineData("example@example.com", "")]                 // tomt lösenord
    public async Task LoginAsUserAsync_ReturnsNull_WhenInfoIncorrect(string inputEmail, string inputPassword)
    {
        // Arrange
        var repo = Substitute.For<IUserRepository>();
        var hasher = new PasswordHasher<User>();
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var bidRepo = Substitute.For<IBidRepository>();
        var service = new UserService(repo, hasher, auctionRepo, bidRepo, TimeProvider.System);

        string email = "example@example.com";
        string password = "Example123!";
        var hash = hasher.HashPassword(null!, password);

        var user = new User(1, email, hash);
        repo.GetByEmailAsync(email).Returns(user);

        // Act
        var result = await service.LogInAsUserAsync(inputEmail, inputPassword);

        // Assert
        Assert.Null(result);
    }

    [Theory]
    [InlineData("kalle@example.com", true)]
    [InlineData("", false)]                              // tom
    [InlineData("   ", false)]                           // bara mellanslag
    [InlineData("abc", false)]                           // inget @
    [InlineData("kalle@", false)]                        // ingen domän
    [InlineData("Kalle <kalle@example.com>", false)]     // namn + adress, inte bara en adress
    public void IsValidEmail_ReturnsExpected(string email, bool expected)
    {
        // Arrange
        var repo = Substitute.For<IUserRepository>();
        var hasher = new PasswordHasher<User>();
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var bidRepo = Substitute.For<IBidRepository>();
        var service = new UserService(repo, hasher, auctionRepo, bidRepo, TimeProvider.System);

        // Act
        var result = service.IsValidEmail(email);

        // Assert
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(254, true)]     // högsta tillåtna längd
    [InlineData(255, false)]    // ett tecken för långt
    public void IsValidEmail_ChecksMaxLength(int length, bool expected)
    {
        // Arrange
        var repo = Substitute.For<IUserRepository>();
        var hasher = new PasswordHasher<User>();
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var bidRepo = Substitute.For<IBidRepository>();
        var service = new UserService(repo, hasher, auctionRepo, bidRepo, TimeProvider.System);

        // "@example.com" är 12 tecken, resten fylls ut med a
        string email = new string('a', length - 12) + "@example.com";

        // Act
        var result = service.IsValidEmail(email);

        // Assert
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("", false)]          // tomt
    [InlineData("        ", false)]  // bara mellanslag
    public void IsValidPassword_ReturnsFalse_WhenEmpty(string password, bool expected)
    {
        // Arrange
        var repo = Substitute.For<IUserRepository>();
        var hasher = new PasswordHasher<User>();
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var bidRepo = Substitute.For<IBidRepository>();
        var service = new UserService(repo, hasher, auctionRepo, bidRepo, TimeProvider.System);

        // Act
        var result = service.IsValidPassword(password);

        // Assert
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(7, false)]      // ett tecken för kort
    [InlineData(8, true)]       // kortaste tillåtna
    [InlineData(128, true)]     // längsta tillåtna
    [InlineData(129, false)]    // ett tecken för långt
    public void IsValidPassword_ChecksLength(int length, bool expected)
    {
        // Arrange
        var repo = Substitute.For<IUserRepository>();
        var hasher = new PasswordHasher<User>();
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var bidRepo = Substitute.For<IBidRepository>();
        var service = new UserService(repo, hasher, auctionRepo, bidRepo, TimeProvider.System);

        string password = new string('a', length);

        // Act
        var result = service.IsValidPassword(password);

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public async Task RegisterAsync_ReturnsNull_WhenEmailAlreadyExists()
    {
        // Arrange
        var repo = Substitute.For<IUserRepository>();
        var hasher = new PasswordHasher<User>();
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var bidRepo = Substitute.For<IBidRepository>();
        var service = new UserService(repo, hasher, auctionRepo, bidRepo, TimeProvider.System);

        string email = "example@example.com";
        var existingUser = new User(1, email, "somehash");
        repo.GetByEmailAsync(email).Returns(existingUser);

        // Act
        var result = await service.RegisterAsync(email, "Example123!");

        // Assert
        Assert.Null(result);
        await repo.DidNotReceive().CreateAsync(Arg.Any<string>(), Arg.Any<string>());
    }

    [Fact]
    public async Task RegisterAsync_CreatesUser_WhenEmailIsNew()
    {
        // Arrange
        var repo = Substitute.For<IUserRepository>();
        var hasher = new PasswordHasher<User>();
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var bidRepo = Substitute.For<IBidRepository>();
        var service = new UserService(repo, hasher, auctionRepo, bidRepo, TimeProvider.System);

        string email = "new@example.com";
        string password = "Example123!";
        var createdUser = new User(5, email, "somehash");
        repo.CreateAsync(email, Arg.Any<string>()).Returns(createdUser);

        // Act
        var result = await service.RegisterAsync(email, password);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(email, result.Email);
        await repo.Received(1).CreateAsync(email, Arg.Any<string>());
    }

    [Fact]
    public async Task RegisterAsync_SavesHash_NotPlainPassword()
    {
        // Arrange
        var repo = Substitute.For<IUserRepository>();
        var hasher = new PasswordHasher<User>();
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var bidRepo = Substitute.For<IBidRepository>();
        var service = new UserService(repo, hasher, auctionRepo, bidRepo, TimeProvider.System);

        string email = "new@example.com";
        string password = "Example123!";
        repo.CreateAsync(email, Arg.Any<string>()).Returns(new User(5, email, "somehash"));

        // Act
        await service.RegisterAsync(email, password);

        // Assert
        await repo.Received(1).CreateAsync(email, Arg.Is<string>(hash =>
            hash != password
            && hasher.VerifyHashedPassword(null!, hash, password) != PasswordVerificationResult.Failed));
    }

    [Fact]
    public async Task GetMyAuctionsAsync_ShowsHighestBid_WhenAuctionIsOngoing()
    {
        // Arrange
        var repo = Substitute.For<IUserRepository>();
        var hasher = new PasswordHasher<User>();
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var bidRepo = Substitute.For<IBidRepository>();
        var service = new UserService(repo, hasher, auctionRepo, bidRepo, TimeProvider.System);

        // pågående: startade igår, slutar imorgon
        var auction = new Auction(1, "Mobil", "Begagnad", 100, "Mobiler", 3, DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1), null, 2);
        var highestBid = new Bid(2, 120, DateTimeOffset.UtcNow, 7, 1);
        var lowerBid = new Bid(1, 100, DateTimeOffset.UtcNow, 6, 1);

        auctionRepo.GetAllAuctionsBySellerIdAsync(2).Returns(new List<Auction> { auction });
        bidRepo.GetByAuctionAsync(1).Returns(new List<Bid> { highestBid, lowerBid });

        // Act
        var result = await service.GetMyAuctionsAsync(2);

        // Assert
        Assert.Equal(AuctionStatus.Ongoing, result[0].Status);
        Assert.Equal(120, result[0].HighestBid);
        Assert.Null(result[0].WinnerId);
    }

    [Fact]
    public async Task GetMyAuctionsAsync_ShowsWinner_WhenAuctionHasEnded()
    {
        // Arrange
        var repo = Substitute.For<IUserRepository>();
        var hasher = new PasswordHasher<User>();
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var bidRepo = Substitute.For<IBidRepository>();
        var service = new UserService(repo, hasher, auctionRepo, bidRepo, TimeProvider.System);

        // avslutad: slutade igår
        var auction = new Auction(1, "Mobil", "Begagnad", 100, "Mobiler", 3, DateTimeOffset.UtcNow.AddDays(-3), DateTimeOffset.UtcNow.AddDays(-1), null, 2);
        var highestBid = new Bid(2, 120, DateTimeOffset.UtcNow, 7, 1);
        var lowerBid = new Bid(1, 100, DateTimeOffset.UtcNow, 6, 1);

        auctionRepo.GetAllAuctionsBySellerIdAsync(2).Returns(new List<Auction> { auction });
        bidRepo.GetByAuctionAsync(1).Returns(new List<Bid> { highestBid, lowerBid });

        // Act
        var result = await service.GetMyAuctionsAsync(2);

        // Assert
        Assert.Equal(AuctionStatus.Ended, result[0].Status);
        Assert.Equal(120, result[0].HighestBid);
        Assert.Equal(7, result[0].WinnerId);
    }

    [Fact]
    public async Task GetMyAuctionsAsync_ShowsNoWinner_WhenEndedAuctionHasNoBids()
    {
        // Arrange
        var repo = Substitute.For<IUserRepository>();
        var hasher = new PasswordHasher<User>();
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var bidRepo = Substitute.For<IBidRepository>();
        var service = new UserService(repo, hasher, auctionRepo, bidRepo, TimeProvider.System);

        // avslutad: slutade igår, men ingen budade
        var auction = new Auction(1, "Mobil", "Begagnad", 100, "Mobiler", 3, DateTimeOffset.UtcNow.AddDays(-3), DateTimeOffset.UtcNow.AddDays(-1), null, 2);

        auctionRepo.GetAllAuctionsBySellerIdAsync(2).Returns(new List<Auction> { auction });
        bidRepo.GetByAuctionAsync(1).Returns(new List<Bid>());

        // Act
        var result = await service.GetMyAuctionsAsync(2);

        // Assert
        Assert.Equal(AuctionStatus.Ended, result[0].Status);
        Assert.Null(result[0].HighestBid);
        Assert.Null(result[0].WinnerId);
    }

    [Fact]
    public async Task GetMyAuctionsAsync_ShowsNoWinner_WhenAuctionIsCancelled()
    {
        // Arrange
        var repo = Substitute.For<IUserRepository>();
        var hasher = new PasswordHasher<User>();
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var bidRepo = Substitute.For<IBidRepository>();
        var service = new UserService(repo, hasher, auctionRepo, bidRepo, TimeProvider.System);

        // avbruten i förrgår, sluttiden har också passerat
        var auction = new Auction(1, "Mobil", "Begagnad", 100, "Mobiler", 3, DateTimeOffset.UtcNow.AddDays(-3), DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(-2), 2);
        var highestBid = new Bid(2, 120, DateTimeOffset.UtcNow, 7, 1);

        auctionRepo.GetAllAuctionsBySellerIdAsync(2).Returns(new List<Auction> { auction });
        bidRepo.GetByAuctionAsync(1).Returns(new List<Bid> { highestBid });

        // Act
        var result = await service.GetMyAuctionsAsync(2);

        // Assert
        Assert.Equal(AuctionStatus.Cancelled, result[0].Status);
        Assert.Null(result[0].HighestBid);
        Assert.Null(result[0].WinnerId);
    }

    [Fact]
    public async Task GetMyAuctionsAsync_ReturnsEmptyList_WhenSellerHasNoAuctions()
    {
        // Arrange
        var repo = Substitute.For<IUserRepository>();
        var hasher = new PasswordHasher<User>();
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var bidRepo = Substitute.For<IBidRepository>();
        var service = new UserService(repo, hasher, auctionRepo, bidRepo, TimeProvider.System);

        auctionRepo.GetAllAuctionsBySellerIdAsync(2).Returns(new List<Auction>());

        // Act
        var result = await service.GetMyAuctionsAsync(2);

        // Assert
        Assert.Empty(result);
    }

    [Fact]
    public async Task GetMyBidsAsync_ReturnsAuctionsBuyerHasBidOn()
    {
        // Arrange
        var repo = Substitute.For<IUserRepository>();
        var hasher = new PasswordHasher<User>();
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var bidRepo = Substitute.For<IBidRepository>();
        var service = new UserService(repo, hasher, auctionRepo, bidRepo, TimeProvider.System);

        
        var auction = new Auction(1, "Mobil", "Begagnad", 100, "Mobiler", 3, DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1), null, 2);
        var buyersBid = new Bid(1, 120, DateTimeOffset.UtcNow, 7, 1);

        auctionRepo.GetAuctionsByBuyerIdAsync(7).Returns(new List<Auction> { auction });
        bidRepo.GetByAuctionAsync(1).Returns(new List<Bid> { buyersBid });

        // Act
        var result = await service.GetMyBidsAsync(7);

        // Assert
        Assert.Single(result);
        Assert.Equal(1, result[0].Id);
        await auctionRepo.DidNotReceive().GetAllAuctionsBySellerIdAsync(Arg.Any<int>());
    }

    [Fact]
    public async Task GetMyBidsAsync_ShowsHighestBid_WhenAuctionIsOngoing()
    {
        // Arrange
        var repo = Substitute.For<IUserRepository>();
        var hasher = new PasswordHasher<User>();
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var bidRepo = Substitute.For<IBidRepository>();
        var service = new UserService(repo, hasher, auctionRepo, bidRepo, TimeProvider.System);

        // pågående: köpare 7 budade 100, någon annan har budat över med 150
        var auction = new Auction(1, "Mobil", "Begagnad", 100, "Mobiler", 3, DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1), null, 2);
        var highestBid = new Bid(2, 150, DateTimeOffset.UtcNow, 8, 1);
        var buyersBid = new Bid(1, 100, DateTimeOffset.UtcNow, 7, 1);

        auctionRepo.GetAuctionsByBuyerIdAsync(7).Returns(new List<Auction> { auction });
        bidRepo.GetByAuctionAsync(1).Returns(new List<Bid> { highestBid, buyersBid });

        // Act
        var result = await service.GetMyBidsAsync(7);

        // Assert
        Assert.Equal(AuctionStatus.Ongoing, result[0].Status);
        Assert.Equal(150, result[0].HighestBid);
        Assert.Null(result[0].WinnerId);
    }

    [Fact]
    public async Task GetMyBidsAsync_ShowsWinner_WhenAuctionHasEnded()
    {
        // Arrange
        var repo = Substitute.For<IUserRepository>();
        var hasher = new PasswordHasher<User>();
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var bidRepo = Substitute.For<IBidRepository>();
        var service = new UserService(repo, hasher, auctionRepo, bidRepo, TimeProvider.System);

        // avslutad igår, köpare 7 hade högsta budet och vann
        var auction = new Auction(1, "Mobil", "Begagnad", 100, "Mobiler", 3, DateTimeOffset.UtcNow.AddDays(-3), DateTimeOffset.UtcNow.AddDays(-1), null, 2);
        var buyersBid = new Bid(2, 150, DateTimeOffset.UtcNow, 7, 1);
        var lowerBid = new Bid(1, 100, DateTimeOffset.UtcNow, 8, 1);

        auctionRepo.GetAuctionsByBuyerIdAsync(7).Returns(new List<Auction> { auction });
        bidRepo.GetByAuctionAsync(1).Returns(new List<Bid> { buyersBid, lowerBid });

        // Act
        var result = await service.GetMyBidsAsync(7);

        // Assert
        Assert.Equal(AuctionStatus.Ended, result[0].Status);
        Assert.Equal(150, result[0].HighestBid);
        Assert.Equal(7, result[0].WinnerId);
    }

    [Fact]
    public async Task GetMyBidsAsync_ShowsNoWinner_WhenBuyerLostTheAuction()
    {
        // Arrange
        var repo = Substitute.For<IUserRepository>();
        var hasher = new PasswordHasher<User>();
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var bidRepo = Substitute.For<IBidRepository>();
        var service = new UserService(repo, hasher, auctionRepo, bidRepo, TimeProvider.System);

        // avslutad igår, köpare 8 vann, köpare 7 förlorade
        var auction = new Auction(1, "Mobil", "Begagnad", 100, "Mobiler", 3, DateTimeOffset.UtcNow.AddDays(-3), DateTimeOffset.UtcNow.AddDays(-1), null, 2);
        var winningBid = new Bid(2, 150, DateTimeOffset.UtcNow, 8, 1);
        var buyersBid = new Bid(1, 100, DateTimeOffset.UtcNow, 7, 1);

        auctionRepo.GetAuctionsByBuyerIdAsync(7).Returns(new List<Auction> { auction });
        bidRepo.GetByAuctionAsync(1).Returns(new List<Bid> { winningBid, buyersBid });

        // Act
        var result = await service.GetMyBidsAsync(7);

        // Assert
        Assert.Equal(AuctionStatus.Ended, result[0].Status);
        Assert.Equal(150, result[0].HighestBid);
        Assert.Null(result[0].WinnerId);
    }

    [Fact]
    public async Task GetMyBidsAsync_ReturnsEmptyList_WhenBuyerHasNoBids()
    {
        // Arrange
        var repo = Substitute.For<IUserRepository>();
        var hasher = new PasswordHasher<User>();
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var bidRepo = Substitute.For<IBidRepository>();
        var service = new UserService(repo, hasher, auctionRepo, bidRepo, TimeProvider.System);

        auctionRepo.GetAuctionsByBuyerIdAsync(7).Returns(new List<Auction>());

        // Act
        var result = await service.GetMyBidsAsync(7);

        // Assert
        Assert.Empty(result);
    }
}
