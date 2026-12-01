using AuctionApi.Models;
using AuctionApi.Repositories.Interfaces;

namespace AuctionApi.Services;

// Affärslogik för auktioner enligt docs/rules.md. Repositoryt skickas in så att det kan mockas i enhetstester.
public class AuctionService(IAuctionRepository repository)
{
    private readonly IAuctionRepository repository = repository;

    // Validerar en ny auktion. Returnerar (auktion, null) om den skapades, annars (null, felmeddelande).
    public async Task<(Auction? Auction, string? Error)> CreateAuctionAsync(
        string name, string description, decimal startPrice, string category, int durationDays, int sellerId)
    {
        if(startPrice < 1) return (null, "Startpriset får inte vara under 1 kr");
        if(durationDays < 1 || durationDays > 7 ) return (null, "Ogiltig auktions längd");

        throw new NotImplementedException();
    }
}
