using AuctionApi.Models;
using AuctionApi.Repositories;
using AuctionApi.Rules;
using Microsoft.Extensions.Configuration;
using MySqlConnector;

namespace SimpleAuctions.IntegrationTests.Bids;

// Ansvarig: Ibuzor
// Testar BidRepository mot testdatabasen (simple_auctions_test). Varje test skapar egna användare
// och en egen auktion med unika e-postadresser, och städar bort allt efteråt.
public class BidIntegrationTests : IAsyncLifetime
{
    private readonly IConfiguration configuration;
    private readonly BidRepository bids;
    private readonly UserRepository users;
    private readonly AuctionRepository auctions;
    private readonly List<int> createdUserIds = [];
    private readonly List<int> createdAuctionIds = [];

    public BidIntegrationTests()
    {
        configuration = new ConfigurationBuilder()
            .AddUserSecrets<BidIntegrationTests>()
            .AddEnvironmentVariables()
            .Build();
        bids = new BidRepository(configuration);
        users = new UserRepository(configuration);
        auctions = new AuctionRepository(configuration);
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        foreach (int id in createdAuctionIds)
            await ExecuteAsync("DELETE FROM bids WHERE auction_id = @id;", ("@id", id));
        foreach (int id in createdAuctionIds)
            await ExecuteAsync("DELETE FROM auctions WHERE id = @id;", ("@id", id));
        foreach (int id in createdUserIds)
            await ExecuteAsync("DELETE FROM users WHERE id = @id;", ("@id", id));
    }

    // --- Hjälpmetoder ---

    private async Task<User> CreateUserAsync()
    {
        var user = await users.CreateAsync($"{Guid.NewGuid():N}@example.test", "not-a-real-hash");
        createdUserIds.Add(user.Id);
        return user;
    }

    // Skapar en auktion med startpris 100 kr. Är started true är den pågående (en timme kvar),
    // annars är den ej startad (start_time och end_time = NULL).
    private async Task<Auction> CreateAuctionAsync(int sellerId, bool started = true)
    {
        var auction = await auctions.CreateAsync("Testauktion", "Integrationstest", 100m, "Övrigt", 7, sellerId);
        createdAuctionIds.Add(auction.Id);
        if (started)
            await ExecuteAsync(
                "UPDATE auctions SET start_time = @start, end_time = @end WHERE id = @id;",
                ("@start", DateTime.UtcNow.AddHours(-1)), ("@end", DateTime.UtcNow.AddHours(1)), ("@id", auction.Id));
        return auction;
    }

    private async Task ExecuteAsync(string sql, params (string Name, object Value)[] parameters)
    {
        string connectionString = configuration.GetConnectionString("AuctionDatabase")!;
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(sql, connection);
        foreach (var (name, value) in parameters)
            command.Parameters.AddWithValue(name, value);
        await command.ExecuteNonQueryAsync();
    }

    // --- Tester ---

    [Fact]
    public async Task CreateAsync_SavesBid_WhenBidIsValid()
    {
        var seller = await CreateUserAsync();
        var buyer = await CreateUserAsync();
        var auction = await CreateAuctionAsync(seller.Id);

        var result = await bids.CreateAsync(auction.Id, 100m, buyer.Id);

        Assert.True(result.Found);
        Assert.Null(result.Error);
        Assert.NotNull(result.Bid);
        var history = await bids.GetByAuctionAsync(auction.Id);
        var saved = Assert.Single(history);
        Assert.Equal(100m, saved.Amount);
        Assert.Equal(buyer.Id, saved.BuyerId);
    }

    [Fact]
    public async Task CreateAsync_SavesSecondBid_WhenRaiseIsExactlyTwentyKronor()
    {
        var seller = await CreateUserAsync();
        var buyer1 = await CreateUserAsync();
        var buyer2 = await CreateUserAsync();
        var auction = await CreateAuctionAsync(seller.Id);
        await bids.CreateAsync(auction.Id, 100m, buyer1.Id);

        var result = await bids.CreateAsync(auction.Id, 120m, buyer2.Id);

        Assert.Null(result.Error);
        Assert.Equal(2, (await bids.GetByAuctionAsync(auction.Id)).Count);
    }

    [Fact]
    public async Task CreateAsync_ReturnsTooLowAndDoesNotSave_WhenRaiseIsLessThanTwentyKronor()
    {
        var seller = await CreateUserAsync();
        var buyer1 = await CreateUserAsync();
        var buyer2 = await CreateUserAsync();
        var auction = await CreateAuctionAsync(seller.Id);
        await bids.CreateAsync(auction.Id, 100m, buyer1.Id);

        var result = await bids.CreateAsync(auction.Id, 119.99m, buyer2.Id);

        Assert.NotNull(result.Error);
        Assert.Equal(BidErrorKind.TooLow, result.Error.Kind);
        Assert.Null(result.Bid);
        Assert.Single(await bids.GetByAuctionAsync(auction.Id));
    }

    [Fact]
    public async Task CreateAsync_ReturnsAlreadyHighestBidderAndDoesNotSave_WhenBuyerBidsAgain()
    {
        var seller = await CreateUserAsync();
        var buyer = await CreateUserAsync();
        var auction = await CreateAuctionAsync(seller.Id);
        await bids.CreateAsync(auction.Id, 100m, buyer.Id);

        var result = await bids.CreateAsync(auction.Id, 140m, buyer.Id);

        Assert.NotNull(result.Error);
        Assert.Equal(BidErrorKind.AlreadyHighestBidder, result.Error.Kind);
        Assert.Null(result.Bid);
        Assert.Single(await bids.GetByAuctionAsync(auction.Id));
    }

    [Fact]
    public async Task CreateAsync_SavesBid_WhenPreviousHighestBidderIsOutbid()
    {
        var seller = await CreateUserAsync();
        var buyer1 = await CreateUserAsync();
        var buyer2 = await CreateUserAsync();
        var auction = await CreateAuctionAsync(seller.Id);
        await bids.CreateAsync(auction.Id, 100m, buyer1.Id);
        await bids.CreateAsync(auction.Id, 120m, buyer2.Id);

        var result = await bids.CreateAsync(auction.Id, 140m, buyer1.Id);

        Assert.Null(result.Error);
        Assert.Equal(3, (await bids.GetByAuctionAsync(auction.Id)).Count);
    }

    [Fact]
    public async Task CreateAsync_ReturnsOwnAuctionAndDoesNotSave_WhenSellerBids()
    {
        var seller = await CreateUserAsync();
        var auction = await CreateAuctionAsync(seller.Id);

        var result = await bids.CreateAsync(auction.Id, 100m, seller.Id);

        Assert.NotNull(result.Error);
        Assert.Equal(BidErrorKind.OwnAuction, result.Error.Kind);
        Assert.Empty(await bids.GetByAuctionAsync(auction.Id));
    }

    [Fact]
    public async Task CreateAsync_ReturnsNotOngoingAndDoesNotSave_WhenAuctionHasNotStarted()
    {
        var seller = await CreateUserAsync();
        var buyer = await CreateUserAsync();
        var auction = await CreateAuctionAsync(seller.Id, started: false);

        var result = await bids.CreateAsync(auction.Id, 100m, buyer.Id);

        Assert.NotNull(result.Error);
        Assert.Equal(BidErrorKind.NotOngoing, result.Error.Kind);
        Assert.Empty(await bids.GetByAuctionAsync(auction.Id));
    }

    [Fact]
    public async Task CreateAsync_ReturnsNotFound_WhenAuctionDoesNotExist()
    {
        var buyer = await CreateUserAsync();

        var result = await bids.CreateAsync(999999, 100m, buyer.Id);

        Assert.False(result.Found);
        Assert.Null(result.Bid);
    }

    // Samtidiga bud: många köpare lägger exakt samma bud (100 kr) på en auktion utan bud, samtidigt.
    // Bara ett får sparas per auktion. De andra måste få TooLow, eftersom högsta bud då är 100 och
    // minsta höjning är 20 kr. Racet är tidsberoende, så vi kör flera omgångar med nya auktioner.
    // Utan transaktion/lås läser flera anrop "inga bud" samtidigt och alla passerar -> testet är rött.
    [Fact]
    public async Task CreateAsync_SavesOnlyOneBid_WhenManyBuyersBidSimultaneously()
    {
        const int rounds = 5;
        const int bidders = 30;
        var seller = await CreateUserAsync();
        var buyers = new List<User>();
        for (int i = 0; i < bidders; i++)
            buyers.Add(await CreateUserAsync());

        for (int round = 0; round < rounds; round++)
        {
            var auction = await CreateAuctionAsync(seller.Id);

            using var start = new ManualResetEventSlim(false);
            var tasks = buyers.Select(buyer => Task.Factory.StartNew(async () =>
            {
                start.Wait();
                return await bids.CreateAsync(auction.Id, 100m, buyer.Id);
            }, TaskCreationOptions.LongRunning).Unwrap()).ToList();
            start.Set();
            var results = await Task.WhenAll(tasks);

            Assert.Single(results, r => r.Bid is not null);
            Assert.Equal(bidders - 1, results.Count(r => r.Error?.Kind == BidErrorKind.TooLow));
            Assert.Single(await bids.GetByAuctionAsync(auction.Id));
        }
    }
}
