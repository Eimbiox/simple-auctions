using AuctionApi.DTOs;
using AuctionApi.Repositories;
using AuctionApi.Repositories.Interfaces;
using AuctionApi.Services;

namespace AuctionApi.Endpoints;

public static class AdminEndpoints
{
    public static void MapAdminEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/admin");

        group.MapPost("/login", async (LoginDto data, AdminService service, HttpContext context) =>
        {
            if (string.IsNullOrWhiteSpace(data.Email) || string.IsNullOrWhiteSpace(data.Password))
            {
                return Results.BadRequest(new { message = "Email and password fields can not be blank" });
            }

            var admin = await service.LoginAsAdminAsync(data.Email.Trim().ToLowerInvariant(), data.Password);

            if (admin == null)
            {
                return Results.Unauthorized();
            }

            context.Session.Clear();
            context.Session.SetInt32("AdminId", admin.Id);
            return Results.Ok(new { admin = new AdminResponseDto(admin.Id, admin.Email) });
        });

    }
}