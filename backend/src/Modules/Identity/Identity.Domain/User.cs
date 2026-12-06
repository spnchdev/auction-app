using BuildingBlocks.Domain;

namespace Identity.Domain;

/// <summary>
/// Registered platform user acting as Buyer and/or Seller with virtual wallet balance and holds.
/// </summary>
public sealed class User : Entity
{
    public string Email { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public string FullName { get; private set; } = string.Empty;
    public string? Phone { get; private set; }
    public decimal Balance { get; private set; }
    public decimal HeldBalance { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public uint Version { get; private set; }

    private User()
    {
    }

    public static User Create(
        string email,
        string passwordHash,
        string fullName,
        string? phone,
        DateTimeOffset now)
    {
        return new User
        {
            Id = Guid.NewGuid(),
            Email = email.Trim().ToLowerInvariant(),
            PasswordHash = passwordHash,
            FullName = fullName.Trim(),
            Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim(),
            Balance = 0m,
            HeldBalance = 0m,
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    public void UpdateProfile(string fullName, string? phone, DateTimeOffset now)
    {
        FullName = fullName.Trim();
        Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();
        UpdatedAt = now;
    }

    public void ChangePasswordHash(string newPasswordHash, DateTimeOffset now)
    {
        PasswordHash = newPasswordHash;
        UpdatedAt = now;
    }

    public WalletTransaction Deposit(decimal amount, DateTimeOffset now)
    {
        if (amount <= 0)
        {
            throw new DomainException("Deposit amount must be greater than zero.", ErrorCodes.ValidationError);
        }

        Balance += amount;
        UpdatedAt = now;
        return WalletTransaction.Create(Id, WalletTransactionType.Deposit, amount, "Virtual wallet deposit", now);
    }

    public WalletTransaction HoldFunds(decimal amount, Guid lotId, DateTimeOffset now)
    {
        if (amount <= 0)
        {
            throw new DomainException("Hold amount must be positive.", ErrorCodes.ValidationError);
        }

        if (Balance < amount)
        {
            throw new DomainException(
                $"Insufficient available balance. Required {amount:F2}, available {Balance:F2}.",
                ErrorCodes.InsufficientBalance);
        }

        Balance -= amount;
        HeldBalance += amount;
        UpdatedAt = now;
        return WalletTransaction.Create(Id, WalletTransactionType.Hold, amount, $"Funds held for lot {lotId}", now, lotId);
    }

    public WalletTransaction ReleaseFunds(decimal amount, Guid lotId, DateTimeOffset now)
    {
        if (amount <= 0)
        {
            throw new DomainException("Release amount must be positive.", ErrorCodes.ValidationError);
        }

        var releaseAmount = Math.Min(amount, HeldBalance);
        HeldBalance -= releaseAmount;
        Balance += releaseAmount;
        UpdatedAt = now;
        return WalletTransaction.Create(Id, WalletTransactionType.Release, releaseAmount, $"Funds released for lot {lotId}", now, lotId);
    }

    public WalletTransaction DebitHeldFunds(decimal amount, Guid lotId, DateTimeOffset now)
    {
        if (amount <= 0)
        {
            throw new DomainException("Debit amount must be positive.", ErrorCodes.ValidationError);
        }

        if (HeldBalance < amount)
        {
            throw new DomainException("Insufficient held balance for settlement.", ErrorCodes.InsufficientBalance);
        }

        HeldBalance -= amount;
        UpdatedAt = now;
        return WalletTransaction.Create(Id, WalletTransactionType.SettlementDebit, amount, $"Settlement debit for lot {lotId}", now, lotId);
    }

    public WalletTransaction CreditPayout(decimal amount, Guid lotId, DateTimeOffset now)
    {
        if (amount <= 0)
        {
            throw new DomainException("Payout amount must be positive.", ErrorCodes.ValidationError);
        }

        Balance += amount;
        UpdatedAt = now;
        return WalletTransaction.Create(Id, WalletTransactionType.EscrowPayout, amount, $"Escrow payout for lot {lotId}", now, lotId);
    }
}
