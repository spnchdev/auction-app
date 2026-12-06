using BuildingBlocks.Domain;
using Catalog.Contracts;
using Catalog.Domain;
using Catalog.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Catalog.Infrastructure.Services;

internal sealed class CatalogLotContract : ICatalogLotContract
{
    private readonly CatalogDbContext _db;
    private readonly TimeProvider _timeProvider;

    public CatalogLotContract(CatalogDbContext db, TimeProvider timeProvider)
    {
        _db = db;
        _timeProvider = timeProvider;
    }

    public async Task<LotSnapshotDto?> GetLotSnapshotAsync(Guid lotId, CancellationToken ct = default)
        => await _db.Lots
            .AsNoTracking()
            .Where(l => l.Id == lotId)
            .Select(l => ToSnapshot(l))
            .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyDictionary<Guid, LotSnapshotDto>> GetLotSnapshotsAsync(
        IReadOnlyCollection<Guid> lotIds,
        CancellationToken ct = default)
    {
        if (lotIds.Count == 0)
        {
            return new Dictionary<Guid, LotSnapshotDto>();
        }

        return await _db.Lots
            .AsNoTracking()
            .Where(l => lotIds.Contains(l.Id))
            .Select(l => ToSnapshot(l))
            .ToDictionaryAsync(l => l.Id, ct);
    }

    public async Task<LotSnapshotDto> UpdateLotForBidAsync(
        Guid lotId,
        uint expectedVersion,
        Guid newWinnerId,
        decimal newPrice,
        int bidsIncrement,
        DateTimeOffset? newEndsAt,
        CancellationToken ct = default)
    {
        var lot = await _db.Lots.FirstOrDefaultAsync(l => l.Id == lotId, ct)
            ?? throw new DomainException("Lot not found.", ErrorCodes.NotFound, 404);

        _db.Entry(lot).Property(l => l.Version).OriginalValue = expectedVersion;
        lot.ApplyBid(newWinnerId, newPrice, bidsIncrement, newEndsAt, _timeProvider.GetUtcNow());

        await SaveWithConcurrencyCheckAsync(lotId, ct);
        return ToSnapshot(lot);
    }

    public async Task<LotSnapshotDto> MarkLotSoldByBuyNowAsync(
        Guid lotId,
        uint expectedVersion,
        Guid buyerId,
        decimal buyNowPrice,
        CancellationToken ct = default)
    {
        var lot = await _db.Lots.FirstOrDefaultAsync(l => l.Id == lotId, ct)
            ?? throw new DomainException("Lot not found.", ErrorCodes.NotFound, 404);

        _db.Entry(lot).Property(l => l.Version).OriginalValue = expectedVersion;
        lot.MarkSoldByBuyNow(buyerId, buyNowPrice, _timeProvider.GetUtcNow());

        await SaveWithConcurrencyCheckAsync(lotId, ct);
        return ToSnapshot(lot);
    }

    public async Task EnsureLotStillActiveAndLeadingAsync(
        Guid lotId,
        uint expectedVersion,
        Guid expectedWinnerId,
        CancellationToken ct = default)
    {
        var lot = await _db.Lots
            .AsNoTracking()
            .Where(l => l.Id == lotId)
            .Select(l => new { l.Version, l.CurrentWinnerId, l.Status, l.CurrentPrice })
            .FirstOrDefaultAsync(ct)
            ?? throw new DomainException("Lot not found.", ErrorCodes.NotFound, 404);

        if (lot.Status != LotStatus.Active)
        {
            throw new DomainException("This auction is not currently active.", ErrorCodes.AuctionNotActive, 400);
        }

        if (lot.Version != expectedVersion || lot.CurrentWinnerId != expectedWinnerId)
        {
            throw new DomainException(
                "The lot was updated by another participant. Please refresh and try again.",
                ErrorCodes.ConcurrencyConflict,
                409,
                new Dictionary<string, object?> { ["currentPrice"] = lot.CurrentPrice });
        }
    }

    private async Task SaveWithConcurrencyCheckAsync(Guid lotId, CancellationToken ct)
    {
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            var latestPrice = await _db.Lots
                .AsNoTracking()
                .Where(l => l.Id == lotId)
                .Select(l => l.CurrentPrice)
                .FirstOrDefaultAsync(ct);

            throw new DomainException(
                "The lot was updated by another participant. Please refresh and try again.",
                ErrorCodes.ConcurrencyConflict,
                409,
                new Dictionary<string, object?> { ["currentPrice"] = latestPrice });
        }
    }

    private static LotSnapshotDto ToSnapshot(Lot l) => new(
        l.Id,
        l.SellerId,
        l.Title,
        l.StartPrice,
        l.BidStep,
        l.CurrentPrice,
        l.ReservePrice,
        l.BuyNowPrice,
        l.CurrentWinnerId,
        l.Status.ToString(),
        l.SoftCloseEnabled,
        l.BidsCount,
        l.EndsAt,
        l.Version);
}
