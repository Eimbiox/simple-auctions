using AuctionApi.Models;
using AuctionApi.Repositories.Interfaces;

namespace AuctionApi.Services;

// Affärslogik för auktioner enligt docs/rules.md. Repositoryt skickas in så att det kan mockas i enhetstester.
public class AuctionService(IAuctionRepository repository)
{
    private readonly IAuctionRepository repository = repository;
    private static readonly string[] ValidCategories = ["Mobiler", "Datorer", "Ljud", "Spel", "Kameror", "Övrigt"];
    private const decimal MinStartPrice = 1m;
    private const int MinDurationDays = 1;
    private const int MaxDurationDays = 7;

    // Validerar en ny auktion. Returnerar (auktion, null) om den skapades, annars (null, felmeddelande).
    public async Task<(Auction? Auction, string? Error)> CreateAuctionAsync(
        string name, string description, decimal startPrice, string category, int durationDays, int sellerId)
    {
        if(startPrice < MinStartPrice) return (null, $"Startpriset får inte vara under {MinStartPrice} kr");
        if(durationDays < MinDurationDays || durationDays > MaxDurationDays ) return (null, $"Längden måste vara {MinDurationDays}–{MaxDurationDays} dagar");
        if(!ValidCategories.Contains(category)) return (null, $"Ogiltig kategori. Giltiga kategorier är: {string.Join(", ", ValidCategories)}.");

        var auction = await repository.CreateAsync(name, description, startPrice, category, durationDays, sellerId);
        return (auction, null);
    }
}
