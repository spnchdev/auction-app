namespace Billing.Contracts;

/// <summary>
/// Cross-module contract for generating settlement invoices when a lot is sold.
/// </summary>
public interface IBillingInvoiceContract
{
    Task<CreatedInvoiceDto> CreateInvoiceForSoldLotAsync(
        Guid lotId,
        string lotTitle,
        Guid buyerId,
        Guid sellerId,
        decimal finalBidAmount,
        CancellationToken ct = default);
}

public sealed record CreatedInvoiceDto(
    Guid InvoiceId,
    string InvoiceNumber,
    decimal TotalAmount);
