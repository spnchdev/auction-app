using Bidding.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Bidding.Infrastructure.Persistence;

public sealed class BiddingDbContext : DbContext
{
    public const string SchemaName = "bidding";

    public DbSet<Bid> Bids => Set<Bid>();
    public DbSet<ProxyBid> ProxyBids => Set<ProxyBid>();

    public BiddingDbContext(DbContextOptions<BiddingDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(SchemaName);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BiddingDbContext).Assembly);
    }
}

internal sealed class BidConfiguration : IEntityTypeConfiguration<Bid>
{
    public void Configure(EntityTypeBuilder<Bid> builder)
    {
        builder.ToTable("bids", BiddingDbContext.SchemaName);
        builder.HasKey(b => b.Id);

        builder.Property(b => b.LotId).HasColumnName("lot_id").IsRequired();
        builder.Property(b => b.BidderId).HasColumnName("bidder_id").IsRequired();
        builder.Property(b => b.Amount).HasColumnName("amount").HasPrecision(18, 2).IsRequired();
        builder.Property(b => b.IsAutoBid).HasColumnName("is_auto_bid").IsRequired();
        builder.Property(b => b.CreatedAt).HasColumnName("created_at").IsRequired();

        builder.HasIndex(b => new { b.LotId, b.CreatedAt }).HasDatabaseName("ix_bids_lot_created_at");
        builder.HasIndex(b => new { b.BidderId, b.LotId }).HasDatabaseName("ix_bids_bidder_lot");
    }
}

internal sealed class ProxyBidConfiguration : IEntityTypeConfiguration<ProxyBid>
{
    public void Configure(EntityTypeBuilder<ProxyBid> builder)
    {
        builder.ToTable("proxy_bids", BiddingDbContext.SchemaName);
        builder.HasKey(p => p.Id);

        builder.Property(p => p.LotId).HasColumnName("lot_id").IsRequired();
        builder.Property(p => p.BidderId).HasColumnName("bidder_id").IsRequired();
        builder.Property(p => p.MaxAmount).HasColumnName("max_amount").HasPrecision(18, 2).IsRequired();
        builder.Property(p => p.HeldAmount).HasColumnName("held_amount").HasPrecision(18, 2).IsRequired();
        builder.Property(p => p.IsActive).HasColumnName("is_active").IsRequired();
        builder.Property(p => p.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(p => p.UpdatedAt).HasColumnName("updated_at").IsRequired();

        builder.HasIndex(p => new { p.LotId, p.BidderId })
            .IsUnique()
            .HasFilter("is_active = true")
            .HasDatabaseName("ux_proxy_bids_lot_bidder_active");
    }
}
