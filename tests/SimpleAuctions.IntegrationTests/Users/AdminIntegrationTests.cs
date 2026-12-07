using AuctionApi.Repositories;
using Microsoft.Extensions.Configuration;

namespace SimpleAuctions.IntegrationTests.Users;

// Ansvarig: Eimantas
public class AdminIntegrationTests
{
    private readonly IConfiguration configuration;

    public AdminIntegrationTests()
    {
        configuration = new ConfigurationBuilder()
            .AddUserSecrets<AdminIntegrationTests>()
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
        const int sellerId = 1; 
        var auction = await auctionRepo.CreateAsync("Mobil", "Begagnad", 100, "Mobiler", 3, sellerId);

        // Act
        await auctionRepo.CancelAsync(auction.Id);
        var cancelled = await auctionRepo.GetByIdAsync(auction.Id);

        // Assert
        Assert.NotNull(cancelled);
        Assert.NotNull(cancelled.CancelledAt);
    }

    [Fact]
    public async Task CancelAsync_SavesCancelledAtInUtc()
    {
        // Arrange
        var auctionRepo = new AuctionRepository(configuration);
        const int sellerId = 1;
        var auction = await auctionRepo.CreateAsync("Mobil", "Begagnad", 100, "Mobiler", 3, sellerId);

        // Act
        await auctionRepo.CancelAsync(auction.Id);
        var cancelled = await auctionRepo.GetByIdAsync(auction.Id);

        // Assert
        Assert.NotNull(cancelled);
        Assert.NotNull(cancelled.CancelledAt);
        var difference = DateTimeOffset.UtcNow - cancelled.CancelledAt.Value;
        Assert.True(difference.Duration() < TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task CancelAsync_DoesNotCancelOtherAuctions()
    {
        // Arrange
        var auctionRepo = new AuctionRepository(configuration);
        const int sellerId = 1;
        var toCancel = await auctionRepo.CreateAsync("Mobil", "Begagnad", 100, "Mobiler", 3, sellerId);
        var other = await auctionRepo.CreateAsync("Dator", "Begagnad", 500, "Datorer", 3, sellerId);

        // Act
        await auctionRepo.CancelAsync(toCancel.Id);
        var otherAfter = await auctionRepo.GetByIdAsync(other.Id);

        // Assert
        Assert.NotNull(otherAfter);
        Assert.Null(otherAfter.CancelledAt);
    }
}
