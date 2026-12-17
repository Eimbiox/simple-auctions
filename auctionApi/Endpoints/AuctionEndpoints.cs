using AuctionApi.DTOs;
using AuctionApi.Repositories;
using AuctionApi.Repositories.Interfaces;
using AuctionApi.Rules;
using AuctionApi.Services;

namespace AuctionApi.Endpoints;

public static class AuctionEndpoints
{
    public static void MapAuctionEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/auctions");
        // Öppen för alla. Filter och sortering via query string, t.ex. ?status=ended&category=Ljud&sort=price
        group.MapGet("", async (string? status, string? category, string? sort, AuctionService service) =>
        {
            var (result, auctions) = await service.ListAuctionsAsync(status, category, sort);
            return result switch
            {
                ListAuctionsResult.Listed => Results.Ok(auctions),
                ListAuctionsResult.InvalidStatus => Results.BadRequest(new { message = "Invalid status. Valid values are: ongoing, ended." }),
                ListAuctionsResult.InvalidCategory => Results.BadRequest(new { message = "Invalid category. Valid categories are: Mobiler, Datorer, Ljud, Spel, Kameror, Övrigt." }),
                _ => Results.BadRequest(new { message = "Invalid sort. Valid values are: ending, price, bids." })
            };
        });
        group.MapGet("/{id:int}", async (int id, HttpContext context, IAuctionRepository auctions,
            IBidRepository bids, TimeProvider time) =>
        {
            var auction = await auctions.GetByIdAsync(id);
            if (auction is null) return Results.NotFound();

            int? viewerId = context.Session.GetInt32("UserId");
            bool isAdmin = context.Session.GetInt32("AdminId") is not null;
            bool isSellerOrAdmin = isAdmin || viewerId == auction.SellerId;
            var status = AuctionRules.GetStatus(auction, time.GetUtcNow());

            // 404 i stället för 403, så att det inte avslöjas att auktionen finns.
            if (!AuctionRules.CanView(status, isSellerOrAdmin)) return Results.NotFound();

            var history = await bids.GetByAuctionAsync(id);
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
                ended = status == AuctionStatus.Ended,
                currentPrice = highest?.Amount,
                winnerId = AuctionRules.CanSeeWinner(status, isSellerOrAdmin) ? highest?.BuyerId : null,
                bids = BidHistory.ToItems(history, viewerId)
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
        group.MapPost("/{id:int}/start", async (int id, HttpContext context, AuctionService service) =>
        {
            int? userId = context.Session.GetInt32("UserId");
            if (userId is null) return Results.Unauthorized();

            var (result, auction) = await service.StartAuctionAsync(id, userId.Value);
            return result switch
            {
                StartAuctionResult.Started => Results.Ok(auction),
                StartAuctionResult.NotFound => Results.NotFound(new { message = "Auction not found." }),
                StartAuctionResult.NotSeller => Results.Json(new { message = "Only the seller can start the auction." }, statusCode: 403),
                _ => Results.BadRequest(new { message = "The auction is already started or cancelled." })
            };
        });
    }
}
