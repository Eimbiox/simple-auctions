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

    // ---- Lista auktioner ----

    // En auktion med budstatistik. Tiderna räknas från Now.
    private static AuctionSummary Summary(int id, DateTimeOffset? start, DateTimeOffset? end,
        DateTimeOffset? cancelledAt = null, string category = "Ljud", decimal startPrice = 100,
        decimal? highestBid = null, int bidCount = 0) =>
        new(new Auction(id, $"Auktion {id}", "Begagnad", startPrice, category, 3, start, end, cancelledAt, SellerId),
            highestBid, bidCount);

    // Startade i går, slutar om endsInHours timmar.
    private static AuctionSummary Ongoing(int id, double endsInHours = 24, string category = "Ljud",
        decimal startPrice = 100, decimal? highestBid = null, int bidCount = 0) =>
        Summary(id, Now.AddDays(-1), Now.AddHours(endsInHours), null, category, startPrice, highestBid, bidCount);

    // Slutade för en timme sedan.
    private static AuctionSummary Ended(int id) => Summary(id, Now.AddDays(-3), Now.AddHours(-1));

    // En service vars repository returnerar de givna auktionerna.
    private static AuctionService ServiceReturning(params AuctionSummary[] summaries)
    {
        var repo = Substitute.For<IAuctionRepository>();
        repo.GetSummariesAsync().Returns(summaries.ToList());
        return new AuctionService(repo, FakeTime());
    }

    [Fact]
    public async Task ListAuctionsAsync_ReturnsOnlyOngoing_ByDefault()
    {
        var service = ServiceReturning(Ongoing(1), Ended(2));

        var (result, auctions) = await service.ListAuctionsAsync(null, null, null);

        Assert.Equal(ListAuctionsResult.Listed, result);
        var auction = Assert.Single(auctions);
        Assert.Equal(1, auction.Id);
        Assert.Equal("ongoing", auction.Status);
    }

    [Fact]
    public async Task ListAuctionsAsync_ReturnsOnlyEnded_WhenStatusIsEnded()
    {
        var service = ServiceReturning(Ongoing(1), Ended(2));

        var (_, auctions) = await service.ListAuctionsAsync("ended", null, null);

        var auction = Assert.Single(auctions);
        Assert.Equal(2, auction.Id);
        Assert.Equal("ended", auction.Status);
    }

    [Fact]
    public async Task ListAuctionsAsync_CountsAsEnded_WhenEndTimeIsExactlyNow()
    {
        var service = ServiceReturning(Summary(1, Now.AddDays(-1), Now));

        var (_, auctions) = await service.ListAuctionsAsync("ended", null, null);

        Assert.Equal(1, Assert.Single(auctions).Id);
    }

    [Fact]
    public async Task ListAuctionsAsync_NeverReturnsNotStartedOrCancelled()
    {
        var service = ServiceReturning(
            Summary(1, null, null),                                          // ej startad
            Summary(2, Now.AddDays(-1), Now.AddDays(1), cancelledAt: Now),   // avbruten
            Ongoing(3));

        var (_, auctions) = await service.ListAuctionsAsync(null, null, null);

        Assert.Equal(3, Assert.Single(auctions).Id);
    }

    [Fact]
    public async Task ListAuctionsAsync_FiltersOnCategory()
    {
        var service = ServiceReturning(Ongoing(1, category: "Ljud"), Ongoing(2, category: "Spel"));

        var (_, auctions) = await service.ListAuctionsAsync(null, "Spel", null);

        Assert.Equal(2, Assert.Single(auctions).Id);
    }

    [Theory]
    [InlineData("active", null, null, ListAuctionsResult.InvalidStatus)]
    [InlineData(null, "ljud", null, ListAuctionsResult.InvalidCategory)]
    [InlineData(null, null, "name", ListAuctionsResult.InvalidSort)]
    public async Task ListAuctionsAsync_ReturnsError_WhenQueryIsInvalid(
        string? status, string? category, string? sort, ListAuctionsResult expected)
    {
        var service = ServiceReturning(Ongoing(1));

        var (result, auctions) = await service.ListAuctionsAsync(status, category, sort);

        Assert.Equal(expected, result);
        Assert.Empty(auctions);
    }

    [Fact]
    public async Task ListAuctionsAsync_UsesHighestBidAsPrice_OrStartPriceWhenNoBids()
    {
        var service = ServiceReturning(
            Ongoing(1, startPrice: 100, highestBid: 250, bidCount: 3),
            Ongoing(2, endsInHours: 48, startPrice: 100));

        var (_, auctions) = await service.ListAuctionsAsync(null, null, null);

        Assert.Equal(250, auctions[0].CurrentPrice);
        Assert.Equal(3, auctions[0].BidCount);
        Assert.Equal(100, auctions[1].CurrentPrice);
        Assert.Equal(0, auctions[1].BidCount);
    }

    [Fact]
    public async Task ListAuctionsAsync_SortsByEndingSoonest_ByDefault()
    {
        var service = ServiceReturning(Ongoing(1, endsInHours: 48), Ongoing(2, endsInHours: 2));

        var (_, auctions) = await service.ListAuctionsAsync(null, null, null);

        Assert.Equal(new[] { 2, 1 }, auctions.Select(a => a.Id));
    }

    [Fact]
    public async Task ListAuctionsAsync_SortsByLowestPrice_WhenSortIsPrice()
    {
        var service = ServiceReturning(
            Ongoing(1, highestBid: 300), Ongoing(2, startPrice: 50), Ongoing(3, highestBid: 150));

        var (_, auctions) = await service.ListAuctionsAsync(null, null, "price");

        Assert.Equal(new[] { 2, 3, 1 }, auctions.Select(a => a.Id));
    }

    [Fact]
    public async Task ListAuctionsAsync_SortsByMostBids_WhenSortIsBids()
    {
        var service = ServiceReturning(
            Ongoing(1, bidCount: 1), Ongoing(2, bidCount: 5), Ongoing(3, bidCount: 0));

        var (_, auctions) = await service.ListAuctionsAsync(null, null, "bids");

        Assert.Equal(new[] { 2, 1, 3 }, auctions.Select(a => a.Id));
    }
}
