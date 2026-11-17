using Catalog.Contracts;
using Catalog.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Catalog.Infrastructure.Services;

internal sealed class CatalogLotContract : ICatalogLotContract
{
    private readonly CatalogDbContext _db;

    public CatalogLotContract(CatalogDbContext db)
    {
        _db = db;
    }

    public async Task<LotSnapshotDto?> GetLotSnapshotAsync(Guid lotId, CancellationToken ct = default)
        => await _db.Lots
            .AsNoTracking()
            .Where(l => l.Id == lotId)
            .Select(l => new LotSnapshotDto(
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
                l.Version))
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
            .Select(l => new LotSnapshotDto(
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
                l.Version))
            .ToDictionaryAsync(l => l.Id, ct);
    }
}
