using BuildingBlocks.Domain;

namespace Bidding.Domain;

/// <summary>
/// Active or historical automatic proxy bid limit configured by a buyer for a lot.
/// </summary>
public sealed class ProxyBid : Entity
{
    public Guid LotId { get; private set; }
    public Guid BidderId { get; private set; }
    public decimal MaxAmount { get; private set; }
    public decimal HeldAmount { get; private set; }
    public bool IsActive { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private ProxyBid()
    {
    }

    public static ProxyBid Create(
        Guid lotId,
        Guid bidderId,
        decimal maxAmount,
        decimal heldAmount,
        bool isActive,
        DateTimeOffset now)
    {
        return new ProxyBid
        {
            Id = Guid.NewGuid(),
            LotId = lotId,
            BidderId = bidderId,
            MaxAmount = maxAmount,
            HeldAmount = heldAmount,
            IsActive = isActive,
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    public void UpdateLimit(decimal newMaxAmount, DateTimeOffset now)
    {
        MaxAmount = newMaxAmount;
        HeldAmount = newMaxAmount;
        UpdatedAt = now;
    }

    public void Deactivate(DateTimeOffset now)
    {
        IsActive = false;
        HeldAmount = 0m;
        UpdatedAt = now;
    }
}
