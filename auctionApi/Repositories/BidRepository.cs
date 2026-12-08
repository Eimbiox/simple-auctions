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
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        // Låser auktionsraden tills transaktionen är klar. Samtidiga bud på samma auktion köar här,
        // så varje bud ser det högsta budet som föregående bud sparade (annars kan flera passera).
        await using (var lockCommand = new MySqlCommand(
            "SELECT id FROM auctions WHERE id = @id FOR UPDATE;", connection, transaction))
        {
            lockCommand.Parameters.AddWithValue("@id", auctionId);
            if (await lockCommand.ExecuteScalarAsync() is null)
                return (null, null, false);
        }

        var auction = await new AuctionRepository(configuration).GetByIdAsync(auctionId);
        if (auction is null)
            return (null, null, false);

        decimal? highestBid = null;
        int? highestBidderId = null;
        await using (var command = new MySqlCommand("""
            SELECT amount, buyer_id FROM bids
            WHERE auction_id = @id ORDER BY amount DESC, id LIMIT 1;
            """, connection, transaction))
        {
            command.Parameters.AddWithValue("@id", auctionId);
            await using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                highestBid = reader.GetDecimal("amount");
                highestBidderId = reader.GetInt32("buyer_id");
            }
        }

        var now = DateTimeOffset.UtcNow;
        var error = BidRules.Check(new BidContext(auction, buyerId, amount, now, highestBid, highestBidderId));
        if (error is not null)
            return (null, error, true); // transaktionen rullas tillbaka när den avslutas utan Commit

        await using var insert = new MySqlCommand("""
            INSERT INTO bids (amount, time, buyer_id, auction_id)
            VALUES (@amount, @time, @buyer, @auction);
            """, connection, transaction);
        insert.Parameters.AddWithValue("@amount", amount);
        insert.Parameters.AddWithValue("@time", now.UtcDateTime);
        insert.Parameters.AddWithValue("@buyer", buyerId);
        insert.Parameters.AddWithValue("@auction", auctionId);
        await insert.ExecuteNonQueryAsync();
        await transaction.CommitAsync();
        var bid = new Bid(checked((int)insert.LastInsertedId), amount, now, buyerId, auctionId);
        return (bid, null, true);
    }
}
