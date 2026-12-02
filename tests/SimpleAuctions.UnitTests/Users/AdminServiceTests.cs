using NSubstitute;
using AuctionApi.Models;                          
using AuctionApi.Repositories.Interfaces;         
using AuctionApi.Services;
using Microsoft.AspNetCore.Identity;

namespace SimpleAuctions.UnitTests.Users;
public class AdminServiceTests
{
    [Fact]
    public async Task LogInAsAdminAsync_ReturnsAdmin_WhenLogInInfoCorrect()
    {
        // Arrange
        var repo = Substitute.For<IAdminRepository>();
        var hasher = new PasswordHasher<Admin>();
        var hash = hasher.HashPassword(null!, "Secret123");
        var admin = new Admin(1, "admin@example.com", hash);
        repo.GetAdminByEmailAsync("admin@example.com").Returns(admin);
        var service = new AdminService(repo, hasher);
    
        // Act
    
        var result = await service.LoginAsAdminAsync("admin@example.com", "Secret123");

        // Assert

        Assert.NotNull(result);
        Assert.Equal("admin@example.com", result.Email);
    }

    [Fact]
    public async Task LogInAsAdminAsync_ReturnsNull_WhenPasswordIsIncorrect()
    {
        // Arrange
        var repo = Substitute.For<IAdminRepository>();
        var hasher = new PasswordHasher<Admin>();
        var hash = hasher.HashPassword(null!, "Secret123");
        var admin = new Admin(1, "admin@example.com", hash);
        repo.GetAdminByEmailAsync("admin@example.com").Returns(admin);
        var service = new AdminService(repo, hasher);
        

        // Act

        var result = await service.LoginAsAdminAsync("admin@example.com", "WrongPassword");

        // Assert

        Assert.Null(result);

    }

    [Fact]
    public async Task LogInAsAdminAsync_ReturnsNull_WhenEmailIsIncorrect()
    {
        // Arrange
        var repo = Substitute.For<IAdminRepository>();
        var hasher = new PasswordHasher<Admin>();
        var hash = hasher.HashPassword(null!, "Secret123");
        var admin = new Admin(1, "admin@example.com", hash);
        repo.GetAdminByEmailAsync("admin@example.com").Returns(admin);
        var service = new AdminService(repo, hasher);
        

        // Act

        var result = await service.LoginAsAdminAsync("admin@wrongEmail.com", "Secret123");

        // Assert

        Assert.Null(result);

    }

    [Fact]
    public async Task LogInAsAdminAsync_ReturnsNull_WhenEmailIsEmpty()
    {
        // Arrange
        var repo = Substitute.For<IAdminRepository>();
        var hasher = new PasswordHasher<Admin>();
        var hash = hasher.HashPassword(null!, "Secret123");
        var admin = new Admin(1, "admin@example.com", hash);
        repo.GetAdminByEmailAsync("admin@example.com").Returns(admin);
        var service = new AdminService(repo, hasher);
        

        // Act

        var result = await service.LoginAsAdminAsync("", "Secret123");

        // Assert

        Assert.Null(result);
        await repo.DidNotReceive().GetAdminByEmailAsync(Arg.Any<string>());

    }
}