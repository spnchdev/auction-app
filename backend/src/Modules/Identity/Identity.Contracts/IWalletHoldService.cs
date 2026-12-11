namespace Identity.Contracts;

/// <summary>
/// Cross-module contract for holding, releasing, and settling user wallet funds.
/// </summary>
public interface IWalletHoldService
{
    Task HoldFundsAsync(Guid userId, decimal amount, Guid lotId, CancellationToken ct = default);
    Task ReleaseFundsAsync(Guid userId, decimal amount, Guid lotId, CancellationToken ct = default);
    Task DebitHeldFundsAsync(Guid userId, decimal amount, Guid lotId, CancellationToken ct = default);
    Task CreditEscrowPayoutAsync(Guid sellerId, decimal amount, Guid lotId, CancellationToken ct = default);
    Task<string> GetMaskedUserNameAsync(Guid userId, CancellationToken ct = default);
}
