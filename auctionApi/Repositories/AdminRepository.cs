using MySqlConnector;
using AuctionApi.Models;
using AuctionApi.Repositories.Interfaces;

namespace AuctionApi.Repositories;

public class AdminRepository(IConfiguration configuration) : IAdminRepository
{
    private readonly string connectionString = configuration.GetConnectionString("AuctionDatabase")
        ?? throw new InvalidOperationException("Missing ConnectionStrings:AuctionDatabase.");

    public async Task<Admin?> GetAdminByEmailAsync(string email)    //Returns a admin
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();

        var sql = "SELECT id, email, password_hash FROM admins WHERE email = @email";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@email", email);

        await using var reader = await command.ExecuteReaderAsync();

        if (await reader.ReadAsync())
        {
            return new Admin(
                reader.GetInt32("id"),
                reader.GetString("email"),
                reader.GetString("password_hash")
            );
        }

        return null;
    }
}
