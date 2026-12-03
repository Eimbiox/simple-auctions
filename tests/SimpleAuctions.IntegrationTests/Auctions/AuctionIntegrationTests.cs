using AuctionApi.Repositories;
using Microsoft.Extensions.Configuration;

namespace SimpleAuctions.IntegrationTests.Auctions;

// Ansvarig: Nikolai
public class AuctionIntegrationTests
{
    private readonly AuctionRepository repository;

    public AuctionIntegrationTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets<AuctionIntegrationTests>()
            .Build();
        repository = new AuctionRepository(configuration);
    }

    [Fact]
    public async Task CreateAsync_SavesAuction_AndGetByIdReturnsIt()
    {
        // Arrange
        const int sellerId = 1; // seed-användaren seller@example.com, måste finnas pga FK

        // Act
        var created = await repository.CreateAsync("Kamera", "Canon EOS, fint skick", 1500, "Kameror", 3, sellerId);
        var fetched = await repository.GetByIdAsync(created.Id);

        // Assert
        Assert.NotNull(fetched);
        Assert.Equal(created.Id, fetched.Id);
        Assert.Equal("Kamera", fetched.Name);
        Assert.Equal("Canon EOS, fint skick", fetched.Description);
        Assert.Equal(1500, fetched.StartPrice);
        Assert.Equal("Kameror", fetched.Category);
        Assert.Equal(3, fetched.DurationDays);
        Assert.Equal(sellerId, fetched.SellerId);
        Assert.Null(fetched.StartTime);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsNull_WhenAuctionDoesNotExist()
    {
        var fetched = await repository.GetByIdAsync(999999); // Ett id som inte finns ska ge null

        Assert.Null(fetched);
    }
}
