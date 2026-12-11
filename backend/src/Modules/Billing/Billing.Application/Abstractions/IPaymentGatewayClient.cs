using Billing.Contracts;

namespace Billing.Application.Abstractions;

/// <summary>
/// PCI-isolated payment gateway adapter that tokenizes card inputs and signs/verifies webhooks.
/// </summary>
public interface IPaymentGatewayClient
{
    Task<GatewayChargeResult> ChargeAsync(
        Guid invoiceId,
        decimal amount,
        PayInvoiceRequest cardInput,
        CancellationToken ct = default);

    bool VerifyWebhookSignature(
        Guid invoiceId,
        string externalTransactionId,
        string status,
        string signature);
}

public sealed record GatewayChargeResult(
    string GatewayToken,
    string ExternalTransactionId,
    bool Succeeded,
    string? FailureReason,
    string WebhookSignature);
