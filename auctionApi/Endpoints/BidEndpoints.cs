using AuctionApi.DTOs;
using AuctionApi.Repositories;
using AuctionApi.Repositories.Interfaces;

namespace AuctionApi.Endpoints;

public static class BidEndpoints
{
    public static void MapBidEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/auctions/{id:int}/bids");
        group.MapGet("", async (int id, IAuctionRepository auctions, IBidRepository bids) =>
        {
            if (await auctions.GetByIdAsync(id) is null) return Results.NotFound();
            return Results.Ok(await bids.GetByAuctionAsync(id));
        });
        group.MapPost("", async (int id, CreateBidDto data, HttpContext context, IBidRepository repository) =>
        {
            int? buyerId = context.Session.GetInt32("UserId");
            if (buyerId is null) return Results.Unauthorized();
            var result = await repository.CreateAsync(id, data.Amount, buyerId.Value);
            if (!result.Found) return Results.NotFound();
            if (result.Error is not null) return Results.BadRequest(new { message = result.Error });
            return Results.Created($"/api/auctions/{id}/bids", result.Bid);
        });
    }
}
