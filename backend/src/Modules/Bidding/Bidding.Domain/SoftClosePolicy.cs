namespace Bidding.Domain;

/// <summary>
/// Anti-sniping Soft Close policy extending auction end time by 5 minutes when a bid arrives within 5 minutes of close.
/// </summary>
public static class SoftClosePolicy
{
    public static readonly TimeSpan Threshold = TimeSpan.FromMinutes(5);
    public static readonly TimeSpan Extension = TimeSpan.FromMinutes(5);

    public static (DateTimeOffset NewEndsAt, bool Extended) Evaluate(
        bool softCloseEnabled,
        DateTimeOffset currentEndsAt,
        DateTimeOffset now)
    {
        if (!softCloseEnabled)
        {
            return (currentEndsAt, false);
        }

        var remaining = currentEndsAt - now;
        if (remaining > TimeSpan.Zero && remaining < Threshold)
        {
            return (now.Add(Extension), true);
        }

        return (currentEndsAt, false);
    }
}
