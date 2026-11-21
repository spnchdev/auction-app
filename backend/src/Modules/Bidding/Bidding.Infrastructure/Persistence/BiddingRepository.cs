using Bidding.Application.Abstractions;
using Bidding.Domain;
using Microsoft.EntityFrameworkCore;

namespace Bidding.Infrastructure.Persistence;

internal sealed class BiddingRepository : IBiddingRepository
{
    private readonly BiddingDbContext _db;

    public BiddingRepository(BiddingDbContext db)
    {
        _db = db;
    }

    public Task<ProxyBid?> GetActiveProxyForUserOnLotAsync(
        Guid lotId,
        Guid bidderId,
        CancellationToken ct = default)
        => _db.ProxyBids.FirstOrDefaultAsync(
            p => p.LotId == lotId && p.BidderId == bidderId && p.IsActive,
            ct);

    public async Task<IReadOnlyList<ProxyBid>> GetActiveProxiesForLotAsync(
        Guid lotId,
        CancellationToken ct = default)
        => await _db.ProxyBids
            .Where(p => p.LotId == lotId && p.IsActive)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Bid>> GetRecentBidsForLotAsync(
        Guid lotId,
        int limit,
        CancellationToken ct = default)
        => await _db.Bids
            .AsNoTracking()
            .Where(b => b.LotId == lotId)
            .OrderByDescending(b => b.CreatedAt)
            .ThenByDescending(b => b.Amount)
            .Take(limit)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Bid>> GetBidsByUserAsync(Guid bidderId, CancellationToken ct = default)
        => await _db.Bids
            .AsNoTracking()
            .Where(b => b.BidderId == bidderId)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<ProxyBid>> GetActiveProxiesForUserAsync(
        Guid bidderId,
        CancellationToken ct = default)
        => await _db.ProxyBids
            .AsNoTracking()
            .Where(p => p.BidderId == bidderId && p.IsActive)
            .ToListAsync(ct);

    public async Task AddBidsAsync(IEnumerable<Bid> bids, CancellationToken ct = default)
        => await _db.Bids.AddRangeAsync(bids, ct);

    public async Task AddProxyBidAsync(ProxyBid proxyBid, CancellationToken ct = default)
        => await _db.ProxyBids.AddAsync(proxyBid, ct);

    public Task SaveChangesAsync(CancellationToken ct = default)
        => _db.SaveChangesAsync(ct);
}
