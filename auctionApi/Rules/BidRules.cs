using AuctionApi.Models;

namespace AuctionApi.Rules;

public static class BidRules
{
    private const decimal MaxAmount = 1_000_000m;
    private const decimal MinRaise = 20m;

    public static string? Validate(decimal? value)
    {
        if (value is null)
            return null; // stomme: regeln för saknat belopp finns inte än (fynd 6)
        decimal amount = value.Value;
        if (amount <= 0)
            return "Amount must be greater than zero.";
        if (amount > MaxAmount)
            return $"Amount must be at most {MaxAmount:N0} kr.";
        if (decimal.Round(amount, 2) != amount)
            return "Amount must have at most two decimal places.";
        return null;
    }

    // Ordningen avgör vilket fel som returneras om flera regler bryts samtidigt:
    // ogiltigt belopp, eget bud (403), ej pågående auktion, för lågt bud.
    public static BidError? Check(BidContext context)
    {
        string? amountError = Validate(context.Amount);
        if (amountError is not null)
            return new BidError(BidErrorKind.InvalidAmount, amountError);

        var auction = context.Auction;
        if (context.BuyerId == auction.SellerId)
            return new BidError(BidErrorKind.OwnAuction, "You cannot bid on your own auction.");

        if (!IsOngoing(auction, context.Now))
            return new BidError(BidErrorKind.NotOngoing, "The auction is not ongoing.");
        if (context.HighestBidderId == context.BuyerId)
            return new BidError(BidErrorKind.AlreadyHighestBidder, "You already have the highest bid.");

        // Första budet: minst startpriset. Följande bud: minst MinRaise över högsta budet.
        decimal minimum = context.HighestBid is null
            ? auction.StartPrice
            : context.HighestBid.Value + MinRaise;
        if (context.Amount < minimum)
            return new BidError(BidErrorKind.TooLow, $"The bid must be at least {minimum} kr.");

        return null;
    }

    // Pågående: startad, inte avbruten och sluttiden är inte nådd (sluttiden är exklusiv).
    private static bool IsOngoing(Auction auction, DateTimeOffset now) =>
        auction.StartTime is not null && auction.EndTime is not null
        && auction.CancelledAt is null
        && now >= auction.StartTime && now < auction.EndTime;
}
