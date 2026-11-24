using BuildingBlocks.Domain;

namespace Billing.Domain;

/// <summary>
/// Fulfillment shipment record created when the seller dispatches a paid lot.
/// </summary>
public sealed class Shipment : Entity
{
    public Guid InvoiceId { get; private set; }
    public string Carrier { get; private set; } = string.Empty;
    public string TrackingNumber { get; private set; } = string.Empty;
    public string ShippingInstructions { get; private set; } = string.Empty;
    public DateTimeOffset ShippedAt { get; private set; }
    public DateTimeOffset? DeliveredAt { get; private set; }

    private Shipment()
    {
    }

    public static Shipment Create(
        Guid invoiceId,
        string carrier,
        string trackingNumber,
        string shippingInstructions,
        DateTimeOffset now)
    {
        return new Shipment
        {
            Id = Guid.NewGuid(),
            InvoiceId = invoiceId,
            Carrier = carrier.Trim(),
            TrackingNumber = trackingNumber.Trim(),
            ShippingInstructions = shippingInstructions,
            ShippedAt = now
        };
    }

    public void MarkDelivered(DateTimeOffset now)
    {
        DeliveredAt = now;
    }
}
