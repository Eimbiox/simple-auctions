namespace AuctionApi.Services;

// Vilken status en auktion har just nu. Räknas ut av UserService.
public enum AuctionStatus
{
    NotStarted,
    Ongoing,
    Ended,
    Cancelled
}
