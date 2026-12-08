using AuctionApi.Repositories;
using Microsoft.Extensions.Configuration;
using MySqlConnector;

namespace SimpleAuctions.IntegrationTests.Auctions;

// Ansvarig: Nikolai
// Varje test får en egen säljare (xUnit skapar en ny instans per test), så testerna inte beror på
// seed-datan. Efter testet raderas säljaren och alla dess auktioner, så testdatabasen hålls ren.
public class AuctionIntegrationTests : IAsyncLifetime
{
    private readonly string connectionString;
    private readonly AuctionRepository repository;
    private readonly UserRepository users;
    private int sellerId;

    public AuctionIntegrationTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets<AuctionIntegrationTests>()
            .AddEnvironmentVariables()
            .Build();
        connectionString = configuration.GetConnectionString("AuctionDatabase")!;
        repository = new AuctionRepository(configuration);
        users = new UserRepository(configuration);
    }

    public async Task InitializeAsync()
    {
        var seller = await users.CreateAsync($"auction-test-{Guid.NewGuid():N}@example.test", "not-a-real-hash");
        sellerId = seller.Id;
    }

    public async Task DisposeAsync()
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand("""
            DELETE FROM auctions WHERE seller_id = @seller;
            DELETE FROM users WHERE id = @seller;
            """, connection);
        command.Parameters.AddWithValue("@seller", sellerId);
        await command.ExecuteNonQueryAsync();
    }

    [Fact]
    public async Task CreateAsync_SavesAuction_AndGetByIdReturnsIt()
    {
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

    [Fact]
    public async Task StartAsync_SetsStartAndEndTime_WhenAuctionIsNotStarted()
    {
        // Arrange
        var created = await repository.CreateAsync("Mobil", "iPhone 12", 2000, "Mobiler", 3, sellerId);
        var start = new DateTimeOffset(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);
        var end = start.AddDays(3);

        // Act
        bool started = await repository.StartAsync(created.Id, start, end);
        var fetched = await repository.GetByIdAsync(created.Id);

        // Assert
        Assert.True(started);
        Assert.Equal(start, fetched!.StartTime);
        Assert.Equal(end, fetched.EndTime);
    }

    // Andra försöket ska inte skriva över starttiden (WHERE start_time IS NULL).
    [Fact]
    public async Task StartAsync_ReturnsFalseAndKeepsFirstStartTime_WhenAlreadyStarted()
    {
        // Arrange
        var created = await repository.CreateAsync("Mobil", "iPhone 12", 2000, "Mobiler", 3, sellerId);
        var first = new DateTimeOffset(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);
        await repository.StartAsync(created.Id, first, first.AddDays(3));

        // Act
        bool startedAgain = await repository.StartAsync(created.Id, first.AddHours(1), first.AddDays(3).AddHours(1));
        var fetched = await repository.GetByIdAsync(created.Id);

        // Assert
        Assert.False(startedAgain);
        Assert.Equal(first, fetched!.StartTime);
    }
}
