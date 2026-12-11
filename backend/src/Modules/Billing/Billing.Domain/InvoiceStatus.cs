namespace Billing.Domain;

/// <summary>
/// Escrow lifecycle status of a settlement invoice.
/// </summary>
public enum InvoiceStatus
{
    Unpaid,
    PaidInEscrow,
    Shipped,
    Completed,
    Cancelled
}
