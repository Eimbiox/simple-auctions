using AuctionApi.Models;
using AuctionApi.Repositories;
using Microsoft.Extensions.Configuration;

namespace SimpleAuctions.IntegrationTests.Users;

// Ansvarig: Eimantas
// Testerna som avbryter auktioner skapar egen säljare och egna auktioner,
// så att de inte beror på seed-datan. Testdatabasen återställs med test-script.sql.
public class AdminIntegrationTests
{
    private readonly IConfiguration configuration;

    public AdminIntegrationTests()
    {
        configuration = new ConfigurationBuilder()
            .AddUserSecrets<AdminIntegrationTests>()
            .AddEnvironmentVariables()
            .Build();
    }

    [Fact]
    public async Task GetAdminByEmailAsync_ReturnsAdmin_WhenEmailExists()
    {
        // Arrange
        var repository = new AdminRepository(configuration);

        // Act
        var admin = await repository.GetAdminByEmailAsync("admin@example.com");

        // Assert
        Assert.NotNull(admin);
        Assert.Equal("admin@example.com", admin.Email);
    }

    [Fact]
    public async Task GetAdminByEmailAsync_ReturnsNull_WhenEmailDoesNotExist()
    {
        // Arrange
        var repository = new AdminRepository(configuration);

        // Act
        var admin = await repository.GetAdminByEmailAsync("does.not.exist@example.com");

        // Assert
        Assert.Null(admin);
    }

    [Fact]
    public async Task CancelAsync_SetsCancelledAt_WhenAuctionExists()
    {
        // Arrange
        var auctionRepo = new AuctionRepository(configuration);
        var seller = await CreateSellerAsync();
        var auction = await auctionRepo.CreateAsync("Mobil", "Begagnad", 100, "Mobiler", 3, seller.Id);

        // Act
        await auctionRepo.CancelAsync(auction.Id);
        var cancelled = await auctionRepo.GetByIdAsync(auction.Id);

        // Assert
        Assert.NotNull(cancelled);
        Assert.NotNull(cancelled.CancelledAt);
    }

    [Fact]
    public async Task CancelAsync_DoesNotCancelOtherAuctions()
    {
        // Arrange
        var auctionRepo = new AuctionRepository(configuration);
        var seller = await CreateSellerAsync();
        var toCancel = await auctionRepo.CreateAsync("Mobil", "Begagnad", 100, "Mobiler", 3, seller.Id);
        var other = await auctionRepo.CreateAsync("Dator", "Begagnad", 500, "Datorer", 3, seller.Id);

        // Act
        await auctionRepo.CancelAsync(toCancel.Id);
        var otherAfter = await auctionRepo.GetByIdAsync(other.Id);

        // Assert
        Assert.NotNull(otherAfter);
        Assert.Null(otherAfter.CancelledAt);
    }

    // Skapar en säljare med unik e-post, så att testet inte beror på seed-datan.
    private async Task<User> CreateSellerAsync()
    {
        var userRepo = new UserRepository(configuration);
        return await userRepo.CreateAsync($"seller-{Guid.NewGuid()}@example.com", "not-a-real-hash");
    }
}
