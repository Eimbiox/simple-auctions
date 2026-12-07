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

        group.MapPost("/auctions/{id:int}/cancel", async (int id, AdminService service, IAuctionRepository auctionRepo, HttpContext context) =>
        {
            int? adminId = context.Session.GetInt32("AdminId");
            int? userId = context.Session.GetInt32("UserId");

            if (adminId == null && userId != null)
            {
                return Results.StatusCode(403);
            }

            if (adminId == null)
            {
                return Results.Unauthorized();
            }
            if (id <= 0)
            {
                return Results.NotFound(new { message = "Id can not be null and must be greater than 0"});
            }

            var auction = await auctionRepo.GetByIdAsync(id);
            if (auction == null)
            {
                return Results.NotFound(new { message = "Auction not found" });
            }

            bool success = await service.CancelAuctionAsync(id);

            if (!success)
            {
                return Results.BadRequest(new { message = "Auction can not be canceled, try again" });
            }

            return Results.Ok();

        });

    }
}