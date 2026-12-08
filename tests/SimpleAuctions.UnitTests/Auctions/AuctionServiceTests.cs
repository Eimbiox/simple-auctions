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
        await repo.DidNotReceiveWithAnyArgs().CreateAsync(default!, default!, default, default!, default, default);
    }
    
    [Theory]
    [InlineData(0)]
    [InlineData(8)]
    [InlineData(-1)]
    public async Task CreateAuctionAsync_ReturnsError_WhenDurationIsOutsideRange(int durationDays)
    {
        var repo = Substitute.For<IAuctionRepository>();
        var service = new AuctionService(repo);

        var (auction, error) = await service.CreateAuctionAsync(
            "Skateboard", "Splitter ny", 200, "Övrigt", durationDays, sellerId: 2);
        
        Assert.Null(auction);
        Assert.NotNull(error);
        await repo.DidNotReceiveWithAnyArgs().CreateAsync(default!, default!, default, default!, default, default);
    }

    [Theory]
    [InlineData("Bilar")]
    [InlineData("")]
    [InlineData("ljud")]
    public async Task CreateAuctionAsync_ReturnsError_WhenCategoryIsInvalid(string category)
    {
        var repo = Substitute.For<IAuctionRepository>();
        var service = new AuctionService(repo);

        var (auction, error) = await service.CreateAuctionAsync(
            "Hörlurar", "Begagnad", 200, category, 5, sellerId: 3);
        
        Assert.Null(auction);
        Assert.NotNull(error);
        await repo.DidNotReceiveWithAnyArgs().CreateAsync(default!, default!, default, default!, default, default);
    }

    [Fact]
    public async Task CreateAuctionAsync_CreatesAuction_WhenAllValuesAreValid()
    {
        // Arrange: skapa mock och service, och säg vad repo.CreateAsync(...) ska returnera med .Returns(...)
        var repo = Substitute.For<IAuctionRepository>();
        var service = new AuctionService(repo);
        repo.CreateAsync("Hörlurar", "Begagnad", 200, "Ljud", 5, 3)
            .Returns(new Auction(1, "Hörlurar", "Begagnad", 200, "Ljud", 5, null, null, null, 3));

        // Act: anropa CreateAuctionAsync med samma giltiga värden
        var (auction, error) = await service.CreateAuctionAsync(
        "Hörlurar", "Begagnad", 200, "Ljud", 5, sellerId: 3);

        // Assert: error är null, auction är inte null (t.ex. Id == 1),
        //         och repo.Received(1).CreateAsync(...) med exakt samma värden
        Assert.Null(error);
        Assert.NotNull(auction);
        Assert.Equal(1, auction.Id);
        await repo.Received(1).CreateAsync("Hörlurar", "Begagnad", 200, "Ljud", 5, 3);
    }

    [Fact]
    public void CiGate_ShouldFail() => Assert.True(false); // tillfälligt, för att testa att CI stoppar
}
