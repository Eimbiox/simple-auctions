using AuctionApi.DTOs;
using AuctionApi.Repositories;
using AuctionApi.Repositories.Interfaces;
using AuctionApi.Services;

namespace AuctionApi.Endpoints;

public static class AuctionEndpoints
{
    public static void MapAuctionEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/auctions");
        group.MapGet("", async (IAuctionRepository repository) => Results.Ok(await repository.GetAllAsync()));
        group.MapGet("/{id:int}", async (int id, IAuctionRepository auctions, IBidRepository bids) =>
        {
            var auction = await auctions.GetByIdAsync(id);
            if (auction is null) return Results.NotFound();
            var history = await bids.GetByAuctionAsync(id);
            bool ended = DateTimeOffset.UtcNow >= auction.EndTime;
            var highest = history.FirstOrDefault();
            return Results.Ok(new
            {
                auction.Id,
                auction.Name,
                auction.Description,
                auction.StartPrice,
                auction.Category,
                auction.DurationDays,
                auction.StartTime,
                auction.EndTime,
                auction.CancelledAt,
                auction.SellerId,
                ended,
                currentPrice = highest?.Amount,
                winnerId = ended ? highest?.BuyerId : null,
                bids = history
            });
        });
        group.MapPost("", async (CreateAuctionDto data, HttpContext context, AuctionService service) =>
        {
            int? sellerId = context.Session.GetInt32("UserId");
            if (sellerId is null) return Results.Unauthorized();
            if (string.IsNullOrWhiteSpace(data.Name) || data.Name.Trim().Length > 200
               || string.IsNullOrWhiteSpace(data.Description))
                return Results.BadRequest(new { message = "Name (1–200 characters) and description are required." });
            var (auction, error) = await service.CreateAuctionAsync(data.Name.Trim(), data.Description.Trim(),
                data.StartPrice, data.Category, data.DurationDays, sellerId.Value);
            if (error is not null) return Results.BadRequest(new { message = error });
            return Results.Created($"/api/auctions/{auction!.Id}", auction);
        });
    }
}
