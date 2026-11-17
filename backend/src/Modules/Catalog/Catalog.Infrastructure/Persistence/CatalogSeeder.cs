using Catalog.Domain;
using Microsoft.EntityFrameworkCore;

namespace Catalog.Infrastructure.Persistence;

/// <summary>
/// Idempotently seeds the 7 default bilingual categories into the catalog schema.
/// </summary>
public static class CatalogSeeder
{
    private static readonly Category[] DefaultCategories =
    [
        Category.Create(Guid.Parse("11111111-1111-1111-1111-111111111101"), "electronics", "Electronics", "Електроніка"),
        Category.Create(Guid.Parse("11111111-1111-1111-1111-111111111102"), "collectibles", "Collectibles", "Колекціонування"),
        Category.Create(Guid.Parse("11111111-1111-1111-1111-111111111103"), "jewelry", "Jewelry", "Ювелірні вироби"),
        Category.Create(Guid.Parse("11111111-1111-1111-1111-111111111104"), "books", "Books", "Книги"),
        Category.Create(Guid.Parse("11111111-1111-1111-1111-111111111105"), "art", "Art", "Мистецтво"),
        Category.Create(Guid.Parse("11111111-1111-1111-1111-111111111106"), "sports", "Sports", "Спорт"),
        Category.Create(Guid.Parse("11111111-1111-1111-1111-111111111107"), "fashion", "Fashion", "Мода")
    ];

    public static async Task SeedCategoriesAsync(CatalogDbContext db, CancellationToken ct = default)
    {
        var existingSlugs = await db.Categories
            .AsNoTracking()
            .Select(c => c.Slug)
            .ToListAsync(ct);

        var existingSet = new HashSet<string>(existingSlugs, StringComparer.OrdinalIgnoreCase);
        var missing = DefaultCategories.Where(c => !existingSet.Contains(c.Slug)).ToList();

        if (missing.Count == 0)
        {
            return;
        }

        await db.Categories.AddRangeAsync(missing, ct);
        await db.SaveChangesAsync(ct);
    }
}
