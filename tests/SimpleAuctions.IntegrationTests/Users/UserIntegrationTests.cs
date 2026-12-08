using AuctionApi.Models;
using AuctionApi.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using MySqlConnector;

namespace SimpleAuctions.IntegrationTests.Users;

// Ansvarig: Eimantas
public class UserIntegrationTests
{
    private readonly IConfiguration configuration;

    public UserIntegrationTests()
    {
        configuration = new ConfigurationBuilder()
            .AddUserSecrets<UserIntegrationTests>()
            .AddEnvironmentVariables()
            .Build();
    }

    [Fact]
    public async Task GetByEmailAsync_ReturnsUser_WhenEmailCorrect()
    {
        //Arrange

        var repo = new UserRepository(configuration);

        //Act

        var user = await repo.GetByEmailAsync("buyer@example.com");

        //Assert

        Assert.NotNull(user);
        Assert.Equal("buyer@example.com", user.Email);

    }

    [Fact]
    public async Task GetByEmailAsync_ReturnsNull_WhenEmailDoesNotExist()
    {
        //Arrange

        var repo = new UserRepository(configuration);

        //Act

        var user = await repo.GetByEmailAsync("doesNotExist@example.com");

        //Assert

        Assert.Null(user);

    }

    [Fact]
    public async Task GetByIdAsync_ReturnsUser_WhenUserWithIdExists()
    {
        //Arrange

        var repo = new UserRepository(configuration);

        //Act

        var user = await repo.GetByIdAsync(1);

        //Assert

        Assert.NotNull(user);
        Assert.Equal(1, user.Id);

    }

    [Fact]
    public async Task GetByIdAsync_ReturnsNull_WhenUserWithIdDoesNotExist()
    {
        //Arrange

        var repo = new UserRepository(configuration);

        //Act

        var user = await repo.GetByIdAsync(-1);

        //Assert

        Assert.Null(user);

    }

    [Fact]
    public async Task CreateAsync_CreatesUser_WhenInfoIsCorrect()
    {
        //Arrange

        var repo = new UserRepository(configuration);
        var hasher = new PasswordHasher<User>();
        var hash = hasher.HashPassword(null!, "User123!");
        var email = $"test-{Guid.NewGuid()}@example.com";
        //Act

        await repo.CreateAsync(email, hash);
        var user = await repo.GetByEmailAsync(email);

        //Assert

        Assert.NotNull(user);
        Assert.Equal(email, user.Email);
        Assert.Equal(hash, user.PasswordHash);
    }

    [Fact]
    public async Task CreateAsync_DoesNotCreateUser_WhenEmailAlreadyExists()
    {
        //Arrange

        var repo = new UserRepository(configuration);
        var hasher = new PasswordHasher<User>();
        var hash = hasher.HashPassword(null!, "User123!");
        var email = $"buyer@example.com";

        //Act + Assert

        await Assert.ThrowsAsync<MySqlException>(() => repo.CreateAsync(email, hash));

    }
}
