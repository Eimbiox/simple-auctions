using NSubstitute;
using AuctionApi.Models;
using AuctionApi.Repositories.Interfaces;
using AuctionApi.Services;

namespace SimpleAuctions.UnitTests.Auctions;

// Ansvarig: Nikolai
public class AuctionServiceTests
{
    // Fast "nu" i testerna, så att vi kan räkna ut exakt vilka tider som ska sättas.
    private static readonly DateTimeOffset Now = new(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);
    private const int SellerId = 1;

    // En auktion som är skapad men inte startad (StartTime, EndTime och CancelledAt är null).
    private static Auction NotStartedAuction(int durationDays = 3) =>
        new(1, "Kamera", "Canon EOS", 1500, "Kameror", durationDays, null, null, null, SellerId);

    // En låtsasklocka som alltid säger att klockan är Now.
    private static TimeProvider FakeTime()
    {
        var time = Substitute.For<TimeProvider>();
        time.GetUtcNow().Returns(Now);
        return time;
    }

    [Theory]
    [InlineData(0)]
    [InlineData(0.99)]
    [InlineData(-1)]
    public async Task CreateAuctionAsync_ReturnsError_WhenStartPriceIsBelowMinimum(decimal startPrice)
    {
        // Arrange
        var repo = Substitute.For<IAuctionRepository>();
        var service = new AuctionService(repo, TimeProvider.System);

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
        var service = new AuctionService(repo, TimeProvider.System);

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
        var service = new AuctionService(repo, TimeProvider.System);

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
        var service = new AuctionService(repo, TimeProvider.System);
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
    public async Task StartAuctionAsync_SetsStartToNowAndEndToNowPlusDuration_WhenSellerStarts()
    {
        // Arrange
        var repo = Substitute.For<IAuctionRepository>();
        repo.GetByIdAsync(1).Returns(NotStartedAuction(durationDays: 3));
        repo.StartAsync(1, Now, Now.AddDays(3)).Returns(true);
        var service = new AuctionService(repo, FakeTime());

        // Act
        var (result, auction) = await service.StartAuctionAsync(1, SellerId);

        // Assert
        Assert.Equal(StartAuctionResult.Started, result);
        Assert.Equal(Now, auction!.StartTime);
        Assert.Equal(Now.AddDays(3), auction.EndTime);
        await repo.Received(1).StartAsync(1, Now, Now.AddDays(3));
    }

    [Fact]
    public async Task StartAuctionAsync_ReturnsNotFound_WhenAuctionDoesNotExist()
    {
        // Arrange
        var repo = Substitute.For<IAuctionRepository>();
        repo.GetByIdAsync(1).Returns((Auction?)null);   // auktionen finns inte
        var service = new AuctionService(repo, FakeTime());

        // Act
        var (result, auction) = await service.StartAuctionAsync(1, SellerId);

        // Assert
        Assert.Equal(StartAuctionResult.NotFound, result);
        Assert.Null(auction);
        await repo.DidNotReceiveWithAnyArgs().StartAsync(default, default, default);
    }

    [Fact]
    public async Task StartAuctionAsync_ReturnsNotSeller_WhenUserIsNotSeller()
    {
        // Arrange
        var repo = Substitute.For<IAuctionRepository>();
        repo.GetByIdAsync(1).Returns(NotStartedAuction());    // ägs av SellerId (1)
        var service = new AuctionService(repo, FakeTime());

        // Act
        var (result, auction) = await service.StartAuctionAsync(1, userId: 2);   // någon annan än säljaren

        // Assert
        Assert.Equal(StartAuctionResult.NotSeller, result);
        Assert.Null(auction);
        await repo.DidNotReceiveWithAnyArgs().StartAsync(default, default, default);
    }

    [Fact]
    public async Task StartAuctionAsync_ReturnsCannotStart_WhenAlreadyStarted()
    {
        // Arrange
        var repo = Substitute.For<IAuctionRepository>();
        repo.GetByIdAsync(1).Returns(NotStartedAuction() with { StartTime = Now.AddHours(-1), EndTime = Now.AddDays(2) });
        var service = new AuctionService(repo, FakeTime());

        // Act
        var (result, auction) = await service.StartAuctionAsync(1, SellerId);

        // Assert
        Assert.Equal(StartAuctionResult.CannotStart, result);
        Assert.Null(auction);
        await repo.DidNotReceiveWithAnyArgs().StartAsync(default, default, default);
    }

    [Fact]
    public async Task StartAuctionAsync_ReturnsCannotStart_WhenCancelled()
    {
        // Arrange
        var repo = Substitute.For<IAuctionRepository>();
        repo.GetByIdAsync(1).Returns(NotStartedAuction() with { CancelledAt = Now.AddHours(-1) });
        var service = new AuctionService(repo, FakeTime());

        // Act
        var (result, auction) = await service.StartAuctionAsync(1, SellerId);

        // Assert
        Assert.Equal(StartAuctionResult.CannotStart, result);
        Assert.Null(auction);
        await repo.DidNotReceiveWithAnyArgs().StartAsync(default, default, default);
    }

    // Två anrop samtidigt: båda ser "ej startad", men databasen låter bara det första lyckas.
    [Fact]
    public async Task StartAuctionAsync_ReturnsCannotStart_WhenSomeoneStartedItFirst()
    {
        // Arrange
        var repo = Substitute.For<IAuctionRepository>();
        repo.GetByIdAsync(1).Returns(NotStartedAuction(durationDays: 3));
        repo.StartAsync(1, Now, Now.AddDays(3)).Returns(false);   // UPDATE påverkade 0 rader
        var service = new AuctionService(repo, FakeTime());

        // Act
        var (result, auction) = await service.StartAuctionAsync(1, SellerId);

        // Assert
        Assert.Equal(StartAuctionResult.CannotStart, result);
        Assert.Null(auction);
        await repo.Received(1).StartAsync(1, Now, Now.AddDays(3));
    }
}
