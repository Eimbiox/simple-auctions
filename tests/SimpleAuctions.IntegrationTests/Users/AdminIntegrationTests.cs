using AuctionApi.Repositories;
using Microsoft.Extensions.Configuration;

namespace SimpleAuctions.IntegrationTests.Users;

// Ansvarig: Eimantas
public class AdminIntegrationTests
{
    private readonly IConfiguration configuration;

    public AdminIntegrationTests()
    {
        configuration = new ConfigurationBuilder()
            .AddUserSecrets<AdminIntegrationTests>()
            .Build();
    }

    [Fact]
    public async Task GetAdminByEmailAsync_ReturnsAdmin_WhenEmailExists()
    {
        // Arrange
        var repository = new AdminRepository(configuration);

        // Act
        var admin = await repository.GetAdminByEmailAsync("admin@example.com");

        // Assert
        Assert.NotNull(admin);
        Assert.Equal("admin@example.com", admin.Email);
    }

    [Fact]
    public async Task GetAdminByEmailAsync_ReturnsNull_WhenEmailDoesNotExist()
    {
        // Arrange
        var repository = new AdminRepository(configuration);

        // Act
        var admin = await repository.GetAdminByEmailAsync("does.not.exist@example.com");

        // Assert
        Assert.Null(admin);
    }
}
