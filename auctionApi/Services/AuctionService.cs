using AuctionApi.DTOs;
using AuctionApi.Models;
using AuctionApi.Repositories.Interfaces;
using AuctionApi.Rules;

namespace AuctionApi.Services;

// Affärslogik för auktioner enligt docs/rules.md. Repository och klocka skickas in så att de kan mockas i enhetstester.
public class AuctionService(IAuctionRepository repository, TimeProvider time)
{
    private readonly IAuctionRepository repository = repository;
    private readonly TimeProvider time = time;

    private static readonly string[] ValidCategories = ["Mobiler", "Datorer", "Ljud", "Spel", "Kameror", "Övrigt"];
    private static readonly string[] ValidStatuses = ["ongoing", "ended"];
    private static readonly string[] ValidSorts = ["ending", "price", "bids"];
    private const decimal MinStartPrice = 1m;
    private const int MinDurationDays = 1;
    private const int MaxDurationDays = 7;

    // Validerar en ny auktion. Returnerar (auktion, null) om den skapades, annars (null, felmeddelande).
    public async Task<(Auction? Auction, string? Error)> CreateAuctionAsync(
        string name, string description, decimal startPrice, string category, int durationDays, int sellerId)
    {
        if (startPrice < MinStartPrice) return (null, $"Start price must be at least {MinStartPrice} kr.");
        if (durationDays < MinDurationDays || durationDays > MaxDurationDays) return (null, $"Duration must be {MinDurationDays}–{MaxDurationDays} days.");
        if (!ValidCategories.Contains(category)) return (null, $"Invalid category. Valid categories are: {string.Join(", ", ValidCategories)}.");

        var auction = await repository.CreateAsync(name, description, startPrice, category, durationDays, sellerId);
        return (auction, null);
    }

    // Startar en auktion. Bara säljaren får starta, och bara en gång.
    public async Task<(StartAuctionResult Result, Auction? Auction)> StartAuctionAsync(int auctionId, int userId)
    {
        var auction = await repository.GetByIdAsync(auctionId);
        if (auction is null) return (StartAuctionResult.NotFound, null);
        if (auction.SellerId != userId) return (StartAuctionResult.NotSeller, null);
        if (auction.StartTime is not null || auction.CancelledAt is not null) return (StartAuctionResult.CannotStart, null);

        var startTime = time.GetUtcNow();
        var endTime = startTime.AddDays(auction.DurationDays);

        // false betyder att någon annan hann starta den mellan GetByIdAsync och StartAsync.
        bool started = await repository.StartAsync(auctionId, startTime, endTime);
        if (!started) return (StartAuctionResult.CannotStart, null);

        return (StartAuctionResult.Started, auction with { StartTime = startTime, EndTime = endTime });
    }

    // Listar pågående eller avslutade auktioner med filter och sortering.
    public async Task<(ListAuctionsResult Result, List<AuctionListItemDto> Auctions)> ListAuctionsAsync(
        string? status, string? category, string? sort)
    {
        status ??= "ongoing";
        sort ??= "ending";
        if (!ValidStatuses.Contains(status)) return (ListAuctionsResult.InvalidStatus, []);
        if (category is not null && !ValidCategories.Contains(category)) return (ListAuctionsResult.InvalidCategory, []);
        if (!ValidSorts.Contains(sort)) return (ListAuctionsResult.InvalidSort, []);
        var now = time.GetUtcNow();

        // Ej startade och avbrutna visas aldrig i listan.
        var filtered = (await repository.GetSummariesAsync())
            .Select(s => (Summary: s, Status: AuctionRules.GetStatus(s.Auction, now)))
            .Where(x => x.Status is AuctionStatus.Ongoing or AuctionStatus.Ended)
            .Select(x => ToListItem(x.Summary, x.Status))
            .Where(a => a.Status == status)
            .Where(a => category is null || a.Category == category);

        var auctions = sort switch
        {
            "price" => filtered.OrderBy(a => a.CurrentPrice).ToList(),
            "bids" => filtered.OrderByDescending(a => a.BidCount).ToList(),
            _ => filtered.OrderBy(a => a.EndTime).ToList() // "ending"
        };

        return (ListAuctionsResult.Listed, auctions);
    }

    // Gör om en auktion till en rad i listan. Status räknas ut av AuctionRules.GetStatus.
    private static AuctionListItemDto ToListItem(AuctionSummary summary, AuctionStatus status)
    {
        var auction = summary.Auction;
        return new(auction.Id, auction.Name, auction.Category, summary.HighestBid ?? auction.StartPrice,
            summary.BidCount, auction.EndTime!.Value, status == AuctionStatus.Ended ? "ended" : "ongoing");
    }
}

public enum StartAuctionResult
{
    Started,
    NotFound,
    NotSeller,
    CannotStart // redan startad eller avbruten
}

public enum ListAuctionsResult
{
    Listed,
    InvalidStatus,
    InvalidCategory,
    InvalidSort
}
