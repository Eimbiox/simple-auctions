using NSubstitute;
using AuctionApi.Models;
using AuctionApi.Repositories.Interfaces;
using AuctionApi.Services;

namespace SimpleAuctions.UnitTests.Auctions;

// Ansvarig: Nikolai
public class AuctionServiceTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(0.99)]
    [InlineData(-1)]
    public async Task CreateAuctionAsync_ReturnsError_WhenStartPriceIsBelowMinimum(decimal startPrice)
    {
        // Arrange
        var repo = Substitute.For<IAuctionRepository>();
        var service = new AuctionService(repo);

        // Act
        var (auction, error) = await service.CreateAuctionAsync(
            "iPhone 13", "Fungerar fint, små repor", startPrice, "Mobiler", 7, sellerId: 1);

        // Assert
        Assert.Null(auction);
        Assert.NotNull(error);
        await repo.DidNotReceiveWithAnyArgs().CreateAsync(default!, default, default);
    }
}
