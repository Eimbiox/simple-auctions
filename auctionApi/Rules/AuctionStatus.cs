namespace AuctionApi.Rules;

// Vilken status en auktion har just nu. Räknas ut av AuctionRules.GetStatus.
public enum AuctionStatus
{
    NotStarted,
    Ongoing,
    Ended,
    Cancelled
}
