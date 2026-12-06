using Billing.Application.Abstractions;
using Billing.Domain;
using Microsoft.EntityFrameworkCore;

namespace Billing.Infrastructure.Persistence;

internal sealed class BillingRepository : IBillingRepository
{
    private readonly BillingDbContext _db;

    public BillingRepository(BillingDbContext db)
    {
        _db = db;
    }

    public Task<Invoice?> GetInvoiceByIdAsync(Guid invoiceId, CancellationToken ct = default)
        => _db.Invoices
            .Include(i => i.Shipment)
            .Include(i => i.Transactions)
            .FirstOrDefaultAsync(i => i.Id == invoiceId, ct);

    public Task<Invoice?> GetInvoiceByLotIdAsync(Guid lotId, CancellationToken ct = default)
        => _db.Invoices
            .Include(i => i.Shipment)
            .Include(i => i.Transactions)
            .FirstOrDefaultAsync(i => i.LotId == lotId, ct);

    public async Task<IReadOnlyList<Invoice>> GetInvoicesForUserAsync(Guid userId, CancellationToken ct = default)
        => await _db.Invoices
            .AsNoTracking()
            .Where(i => i.BuyerId == userId || i.SellerId == userId)
            .OrderByDescending(i => i.CreatedAt)
            .ToListAsync(ct);

    public async Task AddInvoiceAsync(Invoice invoice, CancellationToken ct = default)
        => await _db.Invoices.AddAsync(invoice, ct);

    public async Task AddPaymentTransactionAsync(PaymentTransaction transaction, CancellationToken ct = default)
        => await _db.PaymentTransactions.AddAsync(transaction, ct);

    public async Task AddShipmentAsync(Shipment shipment, CancellationToken ct = default)
        => await _db.Shipments.AddAsync(shipment, ct);

    public Task SaveChangesAsync(CancellationToken ct = default)
        => _db.SaveChangesAsync(ct);

    public async Task<bool> TrySaveChangesAsync(CancellationToken ct = default)
    {
        try
        {
            await _db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }
}
