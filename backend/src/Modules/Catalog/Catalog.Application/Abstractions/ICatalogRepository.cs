using Catalog.Contracts;
using Catalog.Domain;

namespace Catalog.Application.Abstractions;

/// <summary>
/// Persistence abstraction for categories, lots, and lot images.
/// </summary>
public interface ICatalogRepository
{
    Task<IReadOnlyList<Category>> GetCategoriesAsync(CancellationToken ct = default);
    Task<bool> CategoryExistsAsync(Guid categoryId, CancellationToken ct = default);
    Task<Lot?> GetLotForUpdateAsync(Guid lotId, CancellationToken ct = default);
    Task<Lot?> GetLotReadOnlyAsync(Guid lotId, CancellationToken ct = default);
    Task<(IReadOnlyList<Lot> Items, int TotalCount)> QueryLotsAsync(
        LotQueryParameters query,
        CancellationToken ct = default);
    Task<IReadOnlyList<Lot>> GetActiveLotsForHotRankingAsync(CancellationToken ct = default);
    Task<(IReadOnlyList<Lot> Items, int TotalCount)> GetSellerLotsAsync(
        Guid sellerId,
        int page,
        int pageSize,
        CancellationToken ct = default);
    Task AddLotAsync(Lot lot, CancellationToken ct = default);
    Task AddLotImagesAsync(IEnumerable<LotImage> images, CancellationToken ct = default);
    Task IncrementViewsAsync(Guid lotId, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}
