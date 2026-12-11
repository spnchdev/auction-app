using Bidding.Domain;

namespace Bidding.Application.Abstractions;

/// <summary>
/// Persistence abstraction for bids and proxy bids in the bidding schema.
/// </summary>
public interface IBiddingRepository
{
    Task<ProxyBid?> GetActiveProxyForUserOnLotAsync(Guid lotId, Guid bidderId, CancellationToken ct = default);
    Task<IReadOnlyList<ProxyBid>> GetActiveProxiesForLotAsync(Guid lotId, CancellationToken ct = default);
    Task<IReadOnlyList<Bid>> GetRecentBidsForLotAsync(Guid lotId, int limit, CancellationToken ct = default);
    Task<IReadOnlyList<Bid>> GetBidsByUserAsync(Guid bidderId, CancellationToken ct = default);
    Task<IReadOnlyList<ProxyBid>> GetActiveProxiesForUserAsync(Guid bidderId, CancellationToken ct = default);
    Task AddBidsAsync(IEnumerable<Bid> bids, CancellationToken ct = default);
    Task AddProxyBidAsync(ProxyBid proxyBid, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}
