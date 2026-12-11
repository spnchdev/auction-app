using BuildingBlocks.Domain;

namespace Billing.Domain;

/// <summary>
/// Tokenized payment attempt associated with an invoice (zero raw card data stored).
/// </summary>
public sealed class PaymentTransaction : Entity
{
    public Guid InvoiceId { get; private set; }
    public string GatewayToken { get; private set; } = string.Empty;
    public string? ExternalTransactionId { get; private set; }
    public decimal Amount { get; private set; }
    public PaymentTransactionStatus Status { get; private set; }
    public string? FailureReason { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private PaymentTransaction()
    {
    }

    public static PaymentTransaction CreatePending(
        Guid invoiceId,
        string gatewayToken,
        string? externalTransactionId,
        decimal amount,
        DateTimeOffset now)
    {
        return new PaymentTransaction
        {
            Id = Guid.NewGuid(),
            InvoiceId = invoiceId,
            GatewayToken = gatewayToken,
            ExternalTransactionId = externalTransactionId,
            Amount = amount,
            Status = PaymentTransactionStatus.Pending,
            CreatedAt = now
        };
    }

    public void MarkSucceeded(string externalTransactionId)
    {
        ExternalTransactionId = externalTransactionId;
        Status = PaymentTransactionStatus.Succeeded;
        FailureReason = null;
    }

    public void MarkFailed(string reason)
    {
        Status = PaymentTransactionStatus.Failed;
        FailureReason = reason;
    }
}
