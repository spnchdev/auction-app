using Catalog.Domain;
using Catalog.Infrastructure.Persistence;
using Identity.Application.Abstractions;
using Identity.Domain;
using Identity.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CoreApi.Seeding;

/// <summary>
/// Idempotently seeds demo accounts and curated sample lots in Development environments.
/// </summary>
public static class DevelopmentDataSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken ct = default)
    {
        var identityDb = services.GetRequiredService<IdentityDbContext>();
        var catalogDb = services.GetRequiredService<CatalogDbContext>();
        var hasher = services.GetRequiredService<IPasswordHasherService>();
        var timeProvider = services.GetRequiredService<TimeProvider>();

        var now = timeProvider.GetUtcNow();

        var seller = await EnsureUserAsync(
            identityDb, hasher, "seller@auction.local", "SellerPass1", "Olena Kovalenko", 500m, now, ct);
        await EnsureUserAsync(
            identityDb, hasher, "alice@auction.local", "BuyerPass1", "Alice Mercer", 5000m, now, ct);
        await EnsureUserAsync(
            identityDb, hasher, "bob@auction.local", "BuyerPass1", "Bohdan Savchenko", 5000m, now, ct);

        await identityDb.SaveChangesAsync(ct);

        if (await catalogDb.Lots.AsNoTracking().AnyAsync(ct))
        {
            return;
        }

        var categories = await catalogDb.Categories.AsNoTracking().ToDictionaryAsync(c => c.Slug, ct);
        if (categories.Count == 0)
        {
            return;
        }

        var sampleLots = new List<Lot>
        {
            Lot.Create(
                seller.Id,
                categories["electronics"].Id,
                "Leica M3 Double Stroke (1956) + Summicron 50mm f/2",
                "Museum-grade chrome Leica M3 rangefinder serviced in 2025 with crisp shutter curtains and clean viewfinder.",
                ItemCondition.Vintage,
                new Dictionary<string, string> { ["Brand"] = "Leica", ["Year"] = "1956", ["Mount"] = "M-Bayonet" },
                1450m, 50m, 1800m, 2600m, null, now.AddMinutes(45), true, now),

            Lot.Create(
                seller.Id,
                categories["collectibles"].Id,
                "Omega Speedmaster Professional Ref. 145.022",
                "Caliber 861 manual-wind chronograph with stepped dial, original stainless bracelet, and extract from archives.",
                ItemCondition.Vintage,
                new Dictionary<string, string> { ["Caliber"] = "861", ["Case"] = "42mm Steel", ["Year"] = "1974" },
                3200m, 100m, 4000m, 5800m, null, now.AddHours(3), true, now),

            Lot.Create(
                seller.Id,
                categories["art"].Id,
                "Original Oil on Linen — Carpathian Dawn (60x80 cm)",
                "Signed contemporary landscape painting by Lviv artist Taras Melnyk, gallery-framed in oiled oak.",
                ItemCondition.New,
                new Dictionary<string, string> { ["Medium"] = "Oil on linen", ["Dimensions"] = "60 x 80 cm" },
                420m, 25m, null, 950m, null, now.AddHours(12), true, now),

            Lot.Create(
                seller.Id,
                categories["jewelry"].Id,
                "18k Yellow Gold Signet Ring with Carnelian Intaglio",
                "Hand-engraved classical profile intaglio set in solid 18-karat gold bezel, hallmarked 750.",
                ItemCondition.LikeNew,
                new Dictionary<string, string> { ["Metal"] = "18k Gold", ["Stone"] = "Carnelian", ["Weight"] = "11.4g" },
                680m, 30m, 850m, 1400m, null, now.AddHours(48), true, now),

            Lot.Create(
                seller.Id,
                categories["books"].Id,
                "First Edition Architectural Monograph (1968, Slipcased)",
                "Complete hardcover monograph on Brutalist civic architecture with 240 duotone plates and intact slipcase.",
                ItemCondition.Used,
                new Dictionary<string, string> { ["Edition"] = "1st", ["Published"] = "1968", ["Language"] = "English" },
                160m, 10m, null, 340m, null, now.AddHours(120), true, now),

            Lot.Create(
                seller.Id,
                categories["fashion"].Id,
                "Hand-Stitched Full-Grain Bridle Leather Weekender",
                "Vegetable-tanned bridle leather travel bag with solid brass hardware and cotton canvas lining.",
                ItemCondition.New,
                new Dictionary<string, string> { ["Material"] = "Bridle Leather", ["Capacity"] = "42L" },
                300m, 20m, null, 620m, now.AddHours(2), now.AddHours(72), true, now)
        };

        await catalogDb.Lots.AddRangeAsync(sampleLots, ct);
        await catalogDb.SaveChangesAsync(ct);
    }

    private static async Task<User> EnsureUserAsync(
        IdentityDbContext db,
        IPasswordHasherService hasher,
        string email,
        string password,
        string fullName,
        decimal initialDeposit,
        DateTimeOffset now,
        CancellationToken ct)
    {
        var existing = await db.Users.FirstOrDefaultAsync(u => u.Email == email, ct);
        if (existing is not null)
        {
            return existing;
        }

        var user = User.Create(email, "PENDING", fullName, null, now);
        user.ChangePasswordHash(hasher.HashPassword(user, password), now);
        var tx = user.Deposit(initialDeposit, now);

        await db.Users.AddAsync(user, ct);
        await db.WalletTransactions.AddAsync(tx, ct);
        return user;
    }
}
