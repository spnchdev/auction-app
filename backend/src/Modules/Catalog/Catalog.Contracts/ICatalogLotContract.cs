namespace Catalog.Contracts;

/// <summary>
/// Cross-module read contract exposing lot state to Bidding, Billing, and AuctionWorker.
/// </summary>
public interface ICatalogLotContract
{
    Task<LotSnapshotDto?> GetLotSnapshotAsync(Guid lotId, CancellationToken ct = default);
    Task<IReadOnlyDictionary<Guid, LotSnapshotDto>> GetLotSnapshotsAsync(
        IReadOnlyCollection<Guid> lotIds,
        CancellationToken ct = default);
}

public sealed record LotSnapshotDto(
    Guid Id,
    Guid SellerId,
    string Title,
    decimal StartPrice,
    decimal BidStep,
    decimal CurrentPrice,
    decimal? ReservePrice,
    decimal? BuyNowPrice,
    Guid? CurrentWinnerId,
    string Status,
    bool SoftCloseEnabled,
    int BidsCount,
    DateTimeOffset EndsAt,
    uint Version);
