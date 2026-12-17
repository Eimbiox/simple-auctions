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
        group.MapGet("", async (int id, HttpContext context, IAuctionRepository auctions, IBidRepository bids,
            TimeProvider time) =>
        {
            var auction = await auctions.GetByIdAsync(id);
            if (auction is null) return Results.NotFound();

            int? viewerId = context.Session.GetInt32("UserId");
            bool isAdmin = context.Session.GetInt32("AdminId") is not null;
            bool isSellerOrAdmin = isAdmin || viewerId == auction.SellerId;
            var status = AuctionRules.GetStatus(auction, time.GetUtcNow());

            // Samma regel som GET /api/auctions/{id}: 404 i stället för 403, så att det inte avslöjas att auktionen finns.
            if (!AuctionRules.CanView(status, isSellerOrAdmin)) return Results.NotFound();

            return Results.Ok(BidHistory.ToItems(await bids.GetByAuctionAsync(id), viewerId));
        });
    }
}
