namespace Catalog.Domain;

/// <summary>
/// Computes the Hot Lots popularity ranking score S = (W1*B + W2*V) / max(hoursRemaining, epsilon)^alpha.
/// </summary>
public static class PopularityScoreCalculator
{
    public const double BidWeight = 5.0;
    public const double ViewWeight = 1.0;
    public const double UrgencyExponent = 1.5;
    public const double EpsilonHours = 0.05;

    public static double Calculate(int bidsCount, int viewsCount, DateTimeOffset endsAt, DateTimeOffset now)
    {
        var remainingHours = Math.Max((endsAt - now).TotalHours, EpsilonHours);
        var numerator = BidWeight * bidsCount + ViewWeight * viewsCount;
        return numerator / Math.Pow(remainingHours, UrgencyExponent);
    }
}
