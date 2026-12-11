using Billing.Domain;

namespace Billing.Application.Abstractions;

/// <summary>
/// Persistence abstraction for invoices, payment transactions, and shipments.
/// </summary>
public interface IBillingRepository
{
    Task<Invoice?> GetInvoiceByIdAsync(Guid invoiceId, CancellationToken ct = default);
    Task<Invoice?> GetInvoiceByLotIdAsync(Guid lotId, CancellationToken ct = default);
    Task<IReadOnlyList<Invoice>> GetInvoicesForUserAsync(Guid userId, CancellationToken ct = default);
    Task AddInvoiceAsync(Invoice invoice, CancellationToken ct = default);
    Task AddPaymentTransactionAsync(PaymentTransaction transaction, CancellationToken ct = default);
    Task AddShipmentAsync(Shipment shipment, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
    Task<bool> TrySaveChangesAsync(CancellationToken ct = default);
}
