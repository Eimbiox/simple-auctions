using AuctionApi.DTOs;
using AuctionApi.Repositories.Interfaces;
using AuctionApi.Services;

namespace AuctionApi.Endpoints;

public static class UserEndpoints
{
    public static void MapUserEndpoints(this WebApplication app)
    {
        app.MapPost("/api/users", async (CreateUserDto data, UserService service) =>
        {
            string email = data.Email?.Trim().ToLowerInvariant() ?? "";
            string password = data.Password ?? "";

            if (!service.IsValidEmail(email) || !service.IsValidPassword(password))
            {
                return Results.BadRequest(new { message = "A valid email and password (8–128 characters) are required." });
            }

            var user = await service.RegisterAsync(email, password);
            if (user == null)
            {
                return Results.Conflict(new { message = "Email is already registered." });
            }

            return Results.Created($"/api/users/{user.Id}", new UserResponseDto(user.Id, user.Email));
        });
        // Endast egen användare; inga lösenordshashar i API-svaren.
        app.MapGet("/api/users/{id:int}", async (int id, HttpContext context, IUserRepository repository) =>
        {
            int? userId = context.Session.GetInt32("UserId");
            if (userId is null) return Results.Unauthorized();
            if (id != userId) return Results.StatusCode(403);
            var user = await repository.GetByIdAsync(id);
            return user is null ? Results.NotFound() : Results.Ok(new UserResponseDto(user.Id, user.Email));
        });

        app.MapGet("/api/users/me/auctions", async (HttpContext context, UserService service) =>
        {
            int? userId = context.Session.GetInt32("UserId");
            if (userId is null) return Results.Unauthorized();

            var auctions = await service.GetMyAuctionsAsync(userId.Value);

            return Results.Ok(auctions);
            
        });
        app.MapGet("/api/users/me/bids", async (HttpContext context, UserService service) =>
        {
            int? userId = context.Session.GetInt32("UserId");
            if (userId is null) return Results.Unauthorized();

            var auctions = await service.GetMyBidsAsync(userId.Value);

            return Results.Ok(auctions);
            
        });
    }
}
