namespace AuctionApi.DTOs;

// Det som visas per bud i budhistoriken. Inget budgivar-id, bara om budet är betraktarens eget.
public record BidHistoryItemDto(decimal Amount, DateTimeOffset Time, bool IsMine);