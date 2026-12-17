using AuctionApi.Models;

namespace AuctionApi.Rules;

// Gemensamma regler för auktioner, som alla services och endpoints kan använda.
public static class AuctionRules
{
    // now skickas in i stället för att läsas här, så att testerna kan bestämma vad klockan är.
    public static AuctionStatus GetStatus(Auction auction, DateTimeOffset now)
    {
        if (auction.CancelledAt != null)
        {
            return AuctionStatus.Cancelled;
        }

        if (auction.StartTime == null)
        {
            return AuctionStatus.NotStarted;
        }

        if (auction.EndTime <= now)
        {
            return AuctionStatus.Ended;
        }

        return AuctionStatus.Ongoing;
    }

    // Ej startade och avbrutna auktioner visas bara för säljaren och admin.
    public static bool CanView(AuctionStatus status, bool isSellerOrAdmin) =>
        isSellerOrAdmin || status is AuctionStatus.Ongoing or AuctionStatus.Ended;

    // Vinnaren finns bara när auktionen är avslutad och visas bara för säljaren och admin.
    public static bool CanSeeWinner(AuctionStatus status, bool isSellerOrAdmin) =>
        // Avsiktligt fel för demon
        // isSellerOrAdmin && 
        status == AuctionStatus.Ended;
}
