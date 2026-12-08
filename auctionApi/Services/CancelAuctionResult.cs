namespace AuctionApi.Services;

// Svaret från AdminService.CancelAuctionAsync. Endpointen gör om det till en statuskod.
public enum CancelAuctionResult
{
    Cancelled,
    NotFound,
    AlreadyCancelled,
    Ended
}
