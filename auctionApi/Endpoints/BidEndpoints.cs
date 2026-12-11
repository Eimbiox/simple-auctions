using AuctionApi.DTOs;
using AuctionApi.Repositories;
using AuctionApi.Repositories.Interfaces;
using AuctionApi.Rules;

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
            // Saknat belopp (fältet finns inte i JSON) ska ge ett eget fel, inte tolkas som 0 (fynd 6).
            if (data.Amount is null)
                return Results.BadRequest(new { message = BidRules.Validate(null) });
            var result = await repository.CreateAsync(id, data.Amount.Value, buyerId.Value);
            if (!result.Found) return Results.NotFound();
            if (result.Error is not null)
            {
                int statusCode = result.Error.Kind switch
                {
                    BidErrorKind.OwnAuction => 403,
                    BidErrorKind.AlreadyHighestBidder => 409,
                    _ => 400
                };
                return Results.Json(new { message = result.Error.Message }, statusCode: statusCode);
            }
            return Results.Created($"/api/auctions/{id}/bids", result.Bid);
        });
        group.MapGet("", async (int id, HttpContext context, IAuctionRepository auctions, IBidRepository bids) =>
        {
            if (await auctions.GetByIdAsync(id) is null) return Results.NotFound();
            int? viewerId = context.Session.GetInt32("UserId");
            return Results.Ok(BidHistory.ToItems(await bids.GetByAuctionAsync(id), viewerId));
        });
    }
}
