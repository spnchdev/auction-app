using Catalog.Application.Abstractions;
using Catalog.Contracts;
using Catalog.Domain;
using Microsoft.EntityFrameworkCore;

namespace Catalog.Infrastructure.Persistence;

internal sealed class CatalogRepository : ICatalogRepository
{
    private readonly CatalogDbContext _db;

    public CatalogRepository(CatalogDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<Category>> GetCategoriesAsync(CancellationToken ct = default)
        => await _db.Categories
            .AsNoTracking()
            .OrderBy(c => c.NameEn)
            .ToListAsync(ct);

    public Task<bool> CategoryExistsAsync(Guid categoryId, CancellationToken ct = default)
        => _db.Categories.AsNoTracking().AnyAsync(c => c.Id == categoryId, ct);

    public Task<Lot?> GetLotForUpdateAsync(Guid lotId, CancellationToken ct = default)
        => _db.Lots
            .Include(l => l.Category)
            .Include(l => l.Images)
            .FirstOrDefaultAsync(l => l.Id == lotId, ct);

    public Task<Lot?> GetLotReadOnlyAsync(Guid lotId, CancellationToken ct = default)
        => _db.Lots
            .AsNoTracking()
            .Include(l => l.Category)
            .Include(l => l.Images)
            .FirstOrDefaultAsync(l => l.Id == lotId, ct);

    public async Task<(IReadOnlyList<Lot> Items, int TotalCount)> QueryLotsAsync(
        LotQueryParameters query,
        CancellationToken ct = default)
    {
        IQueryable<Lot> lots = _db.Lots
            .AsNoTracking()
            .Include(l => l.Category)
            .Include(l => l.Images);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            var pattern = $"%{term}%";
            lots = lots.Where(l =>
                EF.Functions.ToTsVector("simple", l.Title + " " + l.Description)
                    .Matches(EF.Functions.PlainToTsQuery("simple", term)) ||
                EF.Functions.ILike(l.Title, pattern) ||
                EF.Functions.ILike(l.Description, pattern));
        }

        if (query.CategoryId.HasValue)
        {
            lots = lots.Where(l => l.CategoryId == query.CategoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            var statuses = query.Status
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(s => Enum.TryParse<LotStatus>(s, ignoreCase: true, out var parsed) ? parsed : (LotStatus?)null)
                .Where(s => s.HasValue)
                .Select(s => s!.Value)
                .ToList();

            if (statuses.Count > 0)
            {
                lots = lots.Where(l => statuses.Contains(l.Status));
            }
        }

        if (query.MinPrice.HasValue)
        {
            lots = lots.Where(l => l.CurrentPrice >= query.MinPrice.Value);
        }

        if (query.MaxPrice.HasValue)
        {
            lots = lots.Where(l => l.CurrentPrice <= query.MaxPrice.Value);
        }

        lots = query.SortBy?.Trim().ToLowerInvariant() switch
        {
            "priceasc" => lots.OrderBy(l => l.CurrentPrice).ThenBy(l => l.EndsAt),
            "pricedesc" => lots.OrderByDescending(l => l.CurrentPrice).ThenBy(l => l.EndsAt),
            "endingsoon" => lots.OrderBy(l => l.EndsAt),
            "newest" => lots.OrderByDescending(l => l.CreatedAt),
            _ => lots.OrderByDescending(l => l.PopularityScore).ThenBy(l => l.EndsAt)
        };

        var totalCount = await lots.CountAsync(ct);
        var items = await lots
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(ct);

        return (items, totalCount);
    }

    public async Task<IReadOnlyList<Lot>> GetActiveLotsForHotRankingAsync(CancellationToken ct = default)
        => await _db.Lots
            .AsNoTracking()
            .Include(l => l.Category)
            .Include(l => l.Images)
            .Where(l => l.Status == LotStatus.Active)
            .ToListAsync(ct);

    public async Task<(IReadOnlyList<Lot> Items, int TotalCount)> GetSellerLotsAsync(
        Guid sellerId,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var query = _db.Lots
            .AsNoTracking()
            .Include(l => l.Category)
            .Include(l => l.Images)
            .Where(l => l.SellerId == sellerId)
            .OrderByDescending(l => l.CreatedAt);

        var totalCount = await query.CountAsync(ct);
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, totalCount);
    }

    public async Task AddLotAsync(Lot lot, CancellationToken ct = default)
        => await _db.Lots.AddAsync(lot, ct);

    public async Task AddLotImagesAsync(IEnumerable<LotImage> images, CancellationToken ct = default)
        => await _db.LotImages.AddRangeAsync(images, ct);

    public Task IncrementViewsAsync(Guid lotId, CancellationToken ct = default)
        => _db.Lots
            .Where(l => l.Id == lotId)
            .ExecuteUpdateAsync(s => s.SetProperty(l => l.ViewsCount, l => l.ViewsCount + 1), ct);

    public Task SaveChangesAsync(CancellationToken ct = default)
        => _db.SaveChangesAsync(ct);
}
