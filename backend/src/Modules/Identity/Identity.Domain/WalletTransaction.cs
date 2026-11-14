using BuildingBlocks.Domain;

namespace Identity.Domain;

/// <summary>
/// Immutable audit entry for a user's virtual wallet balance or hold change.
/// </summary>
public sealed class WalletTransaction : Entity
{
    public Guid UserId { get; private set; }
    public Guid? LotId { get; private set; }
    public WalletTransactionType Type { get; private set; }
    public decimal Amount { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }

    private WalletTransaction()
    {
    }

    public static WalletTransaction Create(
        Guid userId,
        WalletTransactionType type,
        decimal amount,
        string description,
        DateTimeOffset now,
        Guid? lotId = null)
    {
        if (amount <= 0)
        {
            throw new DomainException("Transaction amount must be positive.", ErrorCodes.ValidationError);
        }

        return new WalletTransaction
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            LotId = lotId,
            Type = type,
            Amount = amount,
            Description = description,
            CreatedAt = now
        };
    }
}
