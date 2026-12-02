using AuctionApi.Repositories;
using Microsoft.Extensions.Configuration;

namespace SimpleAuctions.IntegrationTests.Users;

// Ansvarig: Eimantas
public class UserIntegrationTests
{
    private readonly IConfiguration configuration;

    public UserIntegrationTests()
    {
        configuration = new ConfigurationBuilder()
            .AddUserSecrets<UserIntegrationTests>()
            .Build();
    }

    [Fact]
    public void Test1()
    {
    }

    [Fact]
    public void Test2()
    {
    }
}
