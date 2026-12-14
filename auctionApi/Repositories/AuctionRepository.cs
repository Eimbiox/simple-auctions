using MySqlConnector;
using AuctionApi.Models;
using AuctionApi.Repositories.Interfaces;

namespace AuctionApi.Repositories;

public class AuctionRepository(IConfiguration configuration) : IAuctionRepository
{
    private readonly string connectionString = configuration.GetConnectionString("AuctionDatabase")
        ?? throw new InvalidOperationException("Missing ConnectionStrings:AuctionDatabase.");

    private const string Columns = """
        id, name, description, start_price, category, duration_days,
        start_time, end_time, cancelled_at, seller_id
        """;

    // Alla auktioner med högsta bud och antal bud. Filtrering och sortering görs i AuctionService.
    public async Task<List<AuctionSummary>> GetSummariesAsync()
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand($"""
            SELECT {Columns},
                (SELECT MAX(amount) FROM bids WHERE bids.auction_id = auctions.id) AS highest_bid,
                (SELECT COUNT(*) FROM bids WHERE bids.auction_id = auctions.id) AS bid_count
            FROM auctions ORDER BY id;
            """, connection);
        await using var reader = await command.ExecuteReaderAsync();
        List<AuctionSummary> summaries = [];
        while (await reader.ReadAsync())
        {
            int highest = reader.GetOrdinal("highest_bid");
            decimal? highestBid = reader.IsDBNull(highest) ? null : reader.GetDecimal(highest);
            summaries.Add(new AuctionSummary(ReadAuction(reader), highestBid, (int)reader.GetInt64("bid_count")));
        }
        return summaries;
    }

    public async Task<Auction?> GetByIdAsync(int id)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(
            $"SELECT {Columns} FROM auctions WHERE id = @id;", connection);
        command.Parameters.AddWithValue("@id", id);
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? ReadAuction(reader) : null;
    }

    public async Task<Auction> CreateAsync(string name, string description, decimal startPrice,
    string category, int durationDays, int sellerId)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand("""
        INSERT INTO auctions (name, description, start_price, category, duration_days, seller_id)
        VALUES (@name, @description, @startPrice, @category, @durationDays, @seller);
        """, connection);
        command.Parameters.AddWithValue("@name", name);
        command.Parameters.AddWithValue("@description", description);
        command.Parameters.AddWithValue("@startPrice", startPrice);
        command.Parameters.AddWithValue("@category", category);
        command.Parameters.AddWithValue("@durationDays", durationDays);
        command.Parameters.AddWithValue("@seller", sellerId);
        await command.ExecuteNonQueryAsync();
        return new Auction(checked((int)command.LastInsertedId), name, description, startPrice,
            category, durationDays, null, null, null, sellerId);
    }

    // Startar bara om auktionen inte redan är startad eller avbruten. Villkoret i WHERE gör att
    // två samtidiga anrop inte båda kan lyckas: det andra påverkar 0 rader och får false.
    public async Task<bool> StartAsync(int id, DateTimeOffset startTime, DateTimeOffset endTime)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand("""
            UPDATE auctions SET start_time = @start, end_time = @end
            WHERE id = @id AND start_time IS NULL AND cancelled_at IS NULL;
            """, connection);
        command.Parameters.AddWithValue("@id", id);
        command.Parameters.AddWithValue("@start", startTime.UtcDateTime);
        command.Parameters.AddWithValue("@end", endTime.UtcDateTime);
        return await command.ExecuteNonQueryAsync() == 1;
    }

    public async Task CancelAsync(int id)
    {
        await using var connection = new MySqlConnection(connectionString);

        await connection.OpenAsync();

        await using var command = new MySqlCommand(
            "UPDATE auctions SET cancelled_at = UTC_TIMESTAMP(6) WHERE id = @id;", connection);
        command.Parameters.AddWithValue("@id", id);

        await command.ExecuteNonQueryAsync();
    }

    public async Task<List<Auction>> GetAllAuctionsBySellerIdAsync(int id)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        string sql = $"SELECT {Columns} FROM auctions WHERE seller_id = @id ORDER BY id;";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@id", id);

        await using var reader = await command.ExecuteReaderAsync();
        List<Auction> myAuctions = [];
        while (await reader.ReadAsync())
        {
            myAuctions.Add(ReadAuction(reader));
        }

        return myAuctions;
    }

    // Alla auktioner där användaren har lagt minst ett bud, även avslutade och avbrutna.
    public async Task<List<Auction>> GetAuctionsByBuyerIdAsync(int buyerId)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        string sql = $"""
            SELECT {Columns} FROM auctions
            WHERE id IN (SELECT auction_id FROM bids WHERE buyer_id = @buyerId)
            ORDER BY id;
            """;

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@buyerId", buyerId);

        await using var reader = await command.ExecuteReaderAsync();
        List<Auction> auctionsWithMyBids = [];
        while (await reader.ReadAsync())
        {
            auctionsWithMyBids.Add(ReadAuction(reader));
        }

        return auctionsWithMyBids;
    }

    private static Auction ReadAuction(MySqlDataReader reader) => new(
        reader.GetInt32("id"),
        reader.GetString("name"),
        reader.GetString("description"),
        reader.GetDecimal("start_price"),
        reader.GetString("category"),
        reader.GetInt32("duration_days"),
        ReadUtc(reader, "start_time"),
        ReadUtc(reader, "end_time"),
        ReadUtc(reader, "cancelled_at"),
        reader.GetInt32("seller_id"));

    private static DateTimeOffset? ReadUtc(MySqlDataReader reader, string column)
    {
        int i = reader.GetOrdinal(column);
        if (reader.IsDBNull(i)) return null;
        return new DateTimeOffset(DateTime.SpecifyKind(reader.GetDateTime(i), DateTimeKind.Utc));
    }
}
