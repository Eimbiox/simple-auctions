using AuctionApi.Models;
using AuctionApi.Repositories.Interfaces;

namespace AuctionApi.Services;

// Affärslogik för auktioner enligt docs/rules.md. Repository och klocka skickas in så att de kan mockas i enhetstester.
public class AuctionService(IAuctionRepository repository, TimeProvider time)
{
    private readonly IAuctionRepository repository = repository;
    private readonly TimeProvider time = time;

    private static readonly string[] ValidCategories = ["Mobiler", "Datorer", "Ljud", "Spel", "Kameror", "Övrigt"];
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
    public Task<(StartAuctionResult Result, Auction? Auction)> StartAuctionAsync(int auctionId, int userId)
        => throw new NotImplementedException();
}

public enum StartAuctionResult
{
    Started,
    NotFound,
    NotSeller,
    CannotStart // redan startad eller avbruten
}
