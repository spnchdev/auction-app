using Billing.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Billing.Infrastructure.Persistence;

public sealed class BillingDbContext : DbContext
{
    public const string SchemaName = "billing";

    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<PaymentTransaction> PaymentTransactions => Set<PaymentTransaction>();
    public DbSet<Shipment> Shipments => Set<Shipment>();

    public BillingDbContext(DbContextOptions<BillingDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(SchemaName);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BillingDbContext).Assembly);
    }
}

internal sealed class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> builder)
    {
        builder.ToTable("invoices", BillingDbContext.SchemaName);
        builder.HasKey(i => i.Id);

        builder.Property(i => i.InvoiceNumber).HasColumnName("invoice_number").HasMaxLength(32).IsRequired();
        builder.HasIndex(i => i.InvoiceNumber).IsUnique();

        builder.Property(i => i.LotId).HasColumnName("lot_id").IsRequired();
        builder.HasIndex(i => i.LotId).IsUnique();

        builder.Property(i => i.BuyerId).HasColumnName("buyer_id").IsRequired();
        builder.Property(i => i.SellerId).HasColumnName("seller_id").IsRequired();
        builder.Property(i => i.FinalBidAmount).HasColumnName("final_bid_amount").HasPrecision(18, 2).IsRequired();
        builder.Property(i => i.PlatformFee).HasColumnName("platform_fee").HasPrecision(18, 2).IsRequired();
        builder.Property(i => i.TotalAmount).HasColumnName("total_amount").HasPrecision(18, 2).IsRequired();
        builder.Property(i => i.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
        builder.Property(i => i.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(i => i.PaidAt).HasColumnName("paid_at");
        builder.Property(i => i.CompletedAt).HasColumnName("completed_at");
        builder.Property(i => i.Version).IsRowVersion();

        builder.HasMany(i => i.Transactions)
            .WithOne()
            .HasForeignKey(t => t.InvoiceId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(i => i.Shipment)
            .WithOne()
            .HasForeignKey<Shipment>(s => s.InvoiceId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(i => i.Transactions).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class PaymentTransactionConfiguration : IEntityTypeConfiguration<PaymentTransaction>
{
    public void Configure(EntityTypeBuilder<PaymentTransaction> builder)
    {
        builder.ToTable("payment_transactions", BillingDbContext.SchemaName);
        builder.HasKey(t => t.Id);

        builder.Property(t => t.InvoiceId).HasColumnName("invoice_id").IsRequired();
        builder.Property(t => t.GatewayToken).HasColumnName("gateway_token").HasMaxLength(128).IsRequired();
        builder.Property(t => t.ExternalTransactionId).HasColumnName("external_transaction_id").HasMaxLength(128);
        builder.Property(t => t.Amount).HasColumnName("amount").HasPrecision(18, 2).IsRequired();
        builder.Property(t => t.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
        builder.Property(t => t.FailureReason).HasColumnName("failure_reason").HasMaxLength(255);
        builder.Property(t => t.CreatedAt).HasColumnName("created_at").IsRequired();
    }
}

internal sealed class ShipmentConfiguration : IEntityTypeConfiguration<Shipment>
{
    public void Configure(EntityTypeBuilder<Shipment> builder)
    {
        builder.ToTable("shipments", BillingDbContext.SchemaName);
        builder.HasKey(s => s.Id);

        builder.Property(s => s.InvoiceId).HasColumnName("invoice_id").IsRequired();
        builder.HasIndex(s => s.InvoiceId).IsUnique();

        builder.Property(s => s.Carrier).HasColumnName("carrier").HasMaxLength(100).IsRequired();
        builder.Property(s => s.TrackingNumber).HasColumnName("tracking_number").HasMaxLength(100).IsRequired();
        builder.Property(s => s.ShippingInstructions).HasColumnName("shipping_instructions").HasMaxLength(500).IsRequired();
        builder.Property(s => s.ShippedAt).HasColumnName("shipped_at").IsRequired();
        builder.Property(s => s.DeliveredAt).HasColumnName("delivered_at");
    }
}
