using System.Text.Json;
using Catalog.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Catalog.Infrastructure.Persistence;

public sealed class CatalogDbContext : DbContext
{
    public const string SchemaName = "catalog";

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Lot> Lots => Set<Lot>();
    public DbSet<LotImage> LotImages => Set<LotImage>();

    public CatalogDbContext(DbContextOptions<CatalogDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(SchemaName);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CatalogDbContext).Assembly);
    }
}

internal sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("categories", CatalogDbContext.SchemaName);
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Slug).HasColumnName("slug").HasMaxLength(64).IsRequired();
        builder.HasIndex(c => c.Slug).IsUnique();

        builder.Property(c => c.NameEn).HasColumnName("name_en").HasMaxLength(100).IsRequired();
        builder.Property(c => c.NameUk).HasColumnName("name_uk").HasMaxLength(100).IsRequired();
    }
}

internal sealed class LotConfiguration : IEntityTypeConfiguration<Lot>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public void Configure(EntityTypeBuilder<Lot> builder)
    {
        builder.ToTable("lots", CatalogDbContext.SchemaName);
        builder.HasKey(l => l.Id);

        builder.Property(l => l.SellerId).HasColumnName("seller_id").IsRequired();
        builder.Property(l => l.CategoryId).HasColumnName("category_id").IsRequired();
        builder.Property(l => l.CurrentWinnerId).HasColumnName("current_winner_id");
        builder.Property(l => l.Title).HasColumnName("title").HasMaxLength(200).IsRequired();
        builder.Property(l => l.Description).HasColumnName("description").HasColumnType("text").IsRequired();
        builder.Property(l => l.ItemCondition)
            .HasColumnName("item_condition")
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        var attributesConverter = new ValueConverter<Dictionary<string, string>, string>(
            v => JsonSerializer.Serialize(v, JsonOptions),
            v => string.IsNullOrWhiteSpace(v)
                ? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                : JsonSerializer.Deserialize<Dictionary<string, string>>(v, JsonOptions)
                  ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase));

        var attributesComparer = new ValueComparer<Dictionary<string, string>>(
            (left, right) =>
                (left == null && right == null) ||
                (left != null && right != null && left.Count == right.Count && !left.Except(right).Any()),
            v => v.Aggregate(0, (acc, kv) => HashCode.Combine(acc, kv.Key, kv.Value)),
            v => new Dictionary<string, string>(v, StringComparer.OrdinalIgnoreCase));

        builder.Property(l => l.Attributes)
            .HasColumnName("attributes")
            .HasColumnType("jsonb")
            .HasConversion(attributesConverter)
            .Metadata.SetValueComparer(attributesComparer);

        builder.Property(l => l.StartPrice).HasColumnName("start_price").HasPrecision(18, 2).IsRequired();
        builder.Property(l => l.BidStep).HasColumnName("bid_step").HasPrecision(18, 2).IsRequired();
        builder.Property(l => l.CurrentPrice).HasColumnName("current_price").HasPrecision(18, 2).IsRequired();
        builder.Property(l => l.ReservePrice).HasColumnName("reserve_price").HasPrecision(18, 2);
        builder.Property(l => l.BuyNowPrice).HasColumnName("buy_now_price").HasPrecision(18, 2);
        builder.Property(l => l.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(l => l.SoftCloseEnabled).HasColumnName("soft_close_enabled").IsRequired();
        builder.Property(l => l.BidsCount).HasColumnName("bids_count").IsRequired();
        builder.Property(l => l.ViewsCount).HasColumnName("views_count").IsRequired();
        builder.Property(l => l.PopularityScore).HasColumnName("popularity_score").IsRequired();
        builder.Property(l => l.StartsAt).HasColumnName("starts_at").IsRequired();
        builder.Property(l => l.EndsAt).HasColumnName("ends_at").IsRequired();
        builder.Property(l => l.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(l => l.Version).IsRowVersion();

        builder.HasOne(l => l.Category)
            .WithMany()
            .HasForeignKey(l => l.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(l => l.Images)
            .WithOne()
            .HasForeignKey(i => i.LotId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(l => l.Images).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(l => new { l.Status, l.EndsAt }).HasDatabaseName("ix_lots_status_ends_at");
        builder.HasIndex(l => new { l.CategoryId, l.Status, l.CurrentPrice }).HasDatabaseName("ix_lots_category_status_price");
        builder.HasIndex(l => new { l.Status, l.PopularityScore }).HasDatabaseName("ix_lots_popularity");
        builder.HasIndex(l => l.Attributes).HasDatabaseName("ix_lots_attributes_gin").HasMethod("gin");
    }
}

internal sealed class LotImageConfiguration : IEntityTypeConfiguration<LotImage>
{
    public void Configure(EntityTypeBuilder<LotImage> builder)
    {
        builder.ToTable("lot_images", CatalogDbContext.SchemaName);
        builder.HasKey(i => i.Id);

        builder.Property(i => i.LotId).HasColumnName("lot_id").IsRequired();
        builder.Property(i => i.FileName).HasColumnName("file_name").HasMaxLength(255).IsRequired();
        builder.Property(i => i.Url).HasColumnName("url").HasMaxLength(500).IsRequired();
        builder.Property(i => i.ContentType).HasColumnName("content_type").HasMaxLength(50).IsRequired();
        builder.Property(i => i.SizeBytes).HasColumnName("size_bytes").IsRequired();
        builder.Property(i => i.SortOrder).HasColumnName("sort_order").IsRequired();
        builder.Property(i => i.CreatedAt).HasColumnName("created_at").IsRequired();

        builder.HasIndex(i => new { i.LotId, i.SortOrder });
    }
}
