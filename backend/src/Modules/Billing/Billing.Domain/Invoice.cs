using BuildingBlocks.Domain;

namespace Billing.Domain;

/// <summary>
/// Settlement invoice governing the escrow lifecycle from Unpaid to Completed.
/// </summary>
public sealed class Invoice : Entity
{
    public const decimal PlatformFeeRate = 0.05m;

    private readonly List<PaymentTransaction> _transactions = [];

    public string InvoiceNumber { get; private set; } = string.Empty;
    public Guid LotId { get; private set; }
    public Guid BuyerId { get; private set; }
    public Guid SellerId { get; private set; }
    public decimal FinalBidAmount { get; private set; }
    public decimal PlatformFee { get; private set; }
    public decimal TotalAmount { get; private set; }
    public InvoiceStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? PaidAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }
    public uint Version { get; private set; }
    public Shipment? Shipment { get; private set; }
    public IReadOnlyCollection<PaymentTransaction> Transactions => _transactions;

    private Invoice()
    {
    }

    public static Invoice Create(
        Guid lotId,
        Guid buyerId,
        Guid sellerId,
        decimal finalBidAmount,
        string invoiceNumber,
        DateTimeOffset now)
    {
        if (finalBidAmount <= 0)
        {
            throw new DomainException("Final bid amount must be positive.", ErrorCodes.ValidationError);
        }

        var fee = Math.Round(finalBidAmount * PlatformFeeRate, 2, MidpointRounding.AwayFromZero);

        return new Invoice
        {
            Id = Guid.NewGuid(),
            InvoiceNumber = invoiceNumber,
            LotId = lotId,
            BuyerId = buyerId,
            SellerId = sellerId,
            FinalBidAmount = finalBidAmount,
            PlatformFee = fee,
            TotalAmount = finalBidAmount + fee,
            Status = InvoiceStatus.Unpaid,
            CreatedAt = now
        };
    }

    public void MarkPaidInEscrow(DateTimeOffset now)
    {
        if (Status != InvoiceStatus.Unpaid)
        {
            throw new DomainException("Invoice cannot be paid in its current state.", ErrorCodes.ValidationError);
        }

        Status = InvoiceStatus.PaidInEscrow;
        PaidAt = now;
    }

    public void MarkShipped(Shipment shipment)
    {
        if (Status != InvoiceStatus.PaidInEscrow)
        {
            throw new DomainException("Invoice must be paid in escrow before shipping.", ErrorCodes.ValidationError);
        }

        Shipment = shipment;
        Status = InvoiceStatus.Shipped;
    }

    public void MarkCompleted(DateTimeOffset now)
    {
        if (Status != InvoiceStatus.Shipped)
        {
            throw new DomainException("Invoice must be shipped before confirming delivery.", ErrorCodes.ValidationError);
        }

        Status = InvoiceStatus.Completed;
        CompletedAt = now;
        Shipment?.MarkDelivered(now);
    }
}
