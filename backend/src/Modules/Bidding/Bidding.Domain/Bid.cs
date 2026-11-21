using BuildingBlocks.Domain;

namespace Bidding.Domain;

/// <summary>
/// Immutable audit record of an accepted manual or automatic bid.
/// </summary>
public sealed class Bid : Entity
{
    public Guid LotId { get; private set; }
    public Guid BidderId { get; private set; }
    public decimal Amount { get; private set; }
    public bool IsAutoBid { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private Bid()
    {
    }

    public static Bid Create(Guid lotId, Guid bidderId, decimal amount, bool isAutoBid, DateTimeOffset now)
    {
        return new Bid
        {
            Id = Guid.NewGuid(),
            LotId = lotId,
            BidderId = bidderId,
            Amount = amount,
            IsAutoBid = isAutoBid,
            CreatedAt = now
        };
    }
}
