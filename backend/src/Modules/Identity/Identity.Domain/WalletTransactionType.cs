namespace Identity.Domain;

/// <summary>
/// Categorizes virtual wallet balance movements for auditability.
/// </summary>
public enum WalletTransactionType
{
    Deposit,
    Hold,
    Release,
    EscrowPayout,
    SettlementDebit
}
