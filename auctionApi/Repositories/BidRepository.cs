using MySqlConnector;
using AuctionApi.Models;
using AuctionApi.Rules;
using AuctionApi.Repositories.Interfaces;

namespace AuctionApi.Repositories;

public class BidRepository(IConfiguration configuration) : IBidRepository
{
    private readonly string connectionString = configuration.GetConnectionString("AuctionDatabase")
        ?? throw new InvalidOperationException("Missing ConnectionStrings:AuctionDatabase.");

    public async Task<List<Bid>> GetByAuctionAsync(int auctionId)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand("""
            SELECT id, amount, time, buyer_id, auction_id FROM bids
            WHERE auction_id = @auction ORDER BY amount DESC, id;
            """, connection);
        command.Parameters.AddWithValue("@auction", auctionId);
        await using var reader = await command.ExecuteReaderAsync();
        List<Bid> bids = [];
        while (await reader.ReadAsync())
            bids.Add(new Bid(reader.GetInt32("id"), reader.GetDecimal("amount"),
                new DateTimeOffset(DateTime.SpecifyKind(reader.GetDateTime("time"), DateTimeKind.Utc)),
                reader.GetInt32("buyer_id"), reader.GetInt32("auction_id")));
        return bids;
    }

    public async Task<(Bid? Bid, BidError? Error, bool Found)> CreateAsync(int auctionId, decimal amount, int buyerId)
    {
        var auction = await new AuctionRepository(configuration).GetByIdAsync(auctionId);
        if (auction is null)
            return (null, null, false);

        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();

        decimal? highestBid;
        await using (var command = new MySqlCommand(
            "SELECT MAX(amount) FROM bids WHERE auction_id = @id;", connection))
        {
            command.Parameters.AddWithValue("@id", auctionId);
            object? value = await command.ExecuteScalarAsync();
            highestBid = value is null or DBNull ? null : Convert.ToDecimal(value);
        }

        var now = DateTimeOffset.UtcNow;
        var error = BidRules.Check(new BidContext(auction, buyerId, amount, now, highestBid));
        if (error is not null)
            return (null, error, true);

        await using var insert = new MySqlCommand("""
            INSERT INTO bids (amount, time, buyer_id, auction_id)
            VALUES (@amount, @time, @buyer, @auction);
            """, connection);
        insert.Parameters.AddWithValue("@amount", amount);
        insert.Parameters.AddWithValue("@time", now.UtcDateTime);
        insert.Parameters.AddWithValue("@buyer", buyerId);
        insert.Parameters.AddWithValue("@auction", auctionId);
        await insert.ExecuteNonQueryAsync();
        var bid = new Bid(checked((int)insert.LastInsertedId), amount, now, buyerId, auctionId);
        return (bid, null, true);
    }
}
