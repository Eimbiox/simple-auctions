using NSubstitute;
using AuctionApi.Models;                          
using AuctionApi.Repositories.Interfaces;         
using AuctionApi.Services;
using Microsoft.AspNetCore.Identity;

namespace SimpleAuctions.UnitTests.Users;
public class AdminServiceTests
{
    [Fact]
    public async Task LogInAsAdminAsync_ReturnsAdmin_WhenLogInInfoCorrect()
    {
        // Arrange
        var repo = Substitute.For<IAdminRepository>();
        var hasher = new PasswordHasher<Admin>();
        var hash = hasher.HashPassword(null!, "Secret123");
        var admin = new Admin(1, "admin@example.com", hash);
        repo.GetAdminByEmailAsync("admin@example.com").Returns(admin);
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var service = new AdminService(repo, hasher, auctionRepo);
    
        // Act
    
        var result = await service.LoginAsAdminAsync("admin@example.com", "Secret123");

        // Assert

        Assert.NotNull(result);
        Assert.Equal("admin@example.com", result.Email);
    }

    [Fact]
    public async Task LogInAsAdminAsync_ReturnsNull_WhenPasswordIsIncorrect()
    {
        // Arrange
        var repo = Substitute.For<IAdminRepository>();
        var hasher = new PasswordHasher<Admin>();
        var hash = hasher.HashPassword(null!, "Secret123");
        var admin = new Admin(1, "admin@example.com", hash);
        repo.GetAdminByEmailAsync("admin@example.com").Returns(admin);
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var service = new AdminService(repo, hasher, auctionRepo);
        

        // Act

        var result = await service.LoginAsAdminAsync("admin@example.com", "WrongPassword");

        // Assert

        Assert.Null(result);

    }

    [Fact]
    public async Task LogInAsAdminAsync_ReturnsNull_WhenEmailIsIncorrect()
    {
        // Arrange
        var repo = Substitute.For<IAdminRepository>();
        var hasher = new PasswordHasher<Admin>();
        var hash = hasher.HashPassword(null!, "Secret123");
        var admin = new Admin(1, "admin@example.com", hash);
        repo.GetAdminByEmailAsync("admin@example.com").Returns(admin);
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var service = new AdminService(repo, hasher, auctionRepo);
        

        // Act

        var result = await service.LoginAsAdminAsync("admin@wrongEmail.com", "Secret123");

        // Assert

        Assert.Null(result);

    }

    [Fact]
    public async Task LogInAsAdminAsync_ReturnsNull_WhenEmailIsEmpty()
    {
        // Arrange
        var repo = Substitute.For<IAdminRepository>();
        var hasher = new PasswordHasher<Admin>();
        var hash = hasher.HashPassword(null!, "Secret123");
        var admin = new Admin(1, "admin@example.com", hash);
        repo.GetAdminByEmailAsync("admin@example.com").Returns(admin);
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var service = new AdminService(repo, hasher, auctionRepo);
        

        // Act

        var result = await service.LoginAsAdminAsync("", "Secret123");

        // Assert

        Assert.Null(result);
        await repo.DidNotReceive().GetAdminByEmailAsync(Arg.Any<string>());

    }

    // Auktioner som admin KAN avbryta
    public static TheoryData<Auction> CancellableAuctions => new()
    {
        // ej startad
        new Auction(1, "Mobil", "Begagnad", 100, "Mobiler", 3, null, null, null, 2),
        // pågående
        new Auction(1, "Mobil", "Begagnad", 100, "Mobiler", 3, DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1), null, 2),
    };

    // Auktioner som admin INTE kan avbryta, och vilket svar servicen ska ge
    public static TheoryData<Auction, CancelAuctionResult> NotCancellableAuctions => new()
    {
        // avslutad i går
        { new Auction(1, "Mobil", "Begagnad", 100, "Mobiler", 3, DateTimeOffset.UtcNow.AddDays(-2), DateTimeOffset.UtcNow.AddDays(-1), null, 2), CancelAuctionResult.Ended },
        // pågående men redan avbruten
        { new Auction(1, "Mobil", "Begagnad", 100, "Mobiler", 3, DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1), DateTimeOffset.UtcNow, 2), CancelAuctionResult.AlreadyCancelled },
        // ej startad men redan avbruten
        { new Auction(1, "Mobil", "Begagnad", 100, "Mobiler", 3, null, null, DateTimeOffset.UtcNow, 2), CancelAuctionResult.AlreadyCancelled },
    };

    [Theory]
    [MemberData(nameof(CancellableAuctions))]
    public async Task CancelAuctionAsync_ReturnsCancelledAndCancelsAuction_WhenAuctionCanBeCancelled(Auction auction)
    {
        // Arrange

        var repo = Substitute.For<IAdminRepository>();
        var hasher = new PasswordHasher<Admin>();
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var service = new AdminService(repo, hasher, auctionRepo);

        auctionRepo.GetByIdAsync(1).Returns(auction);

        // Act

        var result = await service.CancelAuctionAsync(1);

        // Assert

        Assert.Equal(CancelAuctionResult.Cancelled, result);
        await auctionRepo.Received(1).CancelAsync(1);
    }

    [Theory]
    [MemberData(nameof(NotCancellableAuctions))]
    public async Task CancelAuctionAsync_DoesNotCancel_WhenAuctionCannotBeCancelled(Auction auction, CancelAuctionResult expected)
    {
        // Arrange

        var repo = Substitute.For<IAdminRepository>();
        var hasher = new PasswordHasher<Admin>();
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var service = new AdminService(repo, hasher, auctionRepo);

        auctionRepo.GetByIdAsync(1).Returns(auction);

        // Act

        var result = await service.CancelAuctionAsync(1);

        // Assert

        Assert.Equal(expected, result);
        await auctionRepo.DidNotReceive().CancelAsync(Arg.Any<int>());
    }

    [Fact]
    public async Task CancelAuctionAsync_ReturnsNotFound_WhenAuctionDoesNotExist()
    {
        // Arrange

        var repo = Substitute.For<IAdminRepository>();
        var hasher = new PasswordHasher<Admin>();
        var auctionRepo = Substitute.For<IAuctionRepository>();
        var service = new AdminService(repo, hasher, auctionRepo);

        // Act

        var result = await service.CancelAuctionAsync(99);

        // Assert

        Assert.Equal(CancelAuctionResult.NotFound, result);
        await auctionRepo.DidNotReceive().CancelAsync(Arg.Any<int>());
    }
}
