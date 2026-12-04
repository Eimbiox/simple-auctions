namespace AuctionApi.Rules;

public static class BidRules
{
    private const decimal MaxAmount = 1_000_000m;

    public static string? Validate(decimal amount)
    {
        if (amount <= 0)
            return "Amount must be greater than zero.";
        if (amount > MaxAmount)
            return $"Amount must be at most {MaxAmount:N0} kr.";
        if (decimal.Round(amount, 2) != amount)
            return "Amount must have at most two decimal places.";
        return null;
    }

    // Skelett (TDD, steg röd): kontrollerar ännu ingenting. Implementeras i nästa steg.
    public static BidError? Check(BidContext context) => null;
}
