namespace Catalog.Domain;

/// <summary>
/// Lifecycle states of an auction lot.
/// </summary>
public enum LotStatus
{
    Scheduled,
    Active,
    Ended,
    Sold,
    Unsold,
    Cancelled
}
