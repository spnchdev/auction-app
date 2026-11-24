using Billing.Domain;
using BuildingBlocks.Domain;
using FluentAssertions;

namespace AuctionPlatform.UnitTests.Billing;

public sealed class InvoiceDomainTests
{
    [Fact]
    public void Create_ShouldComputeFivePercentPlatformFeeAndTotal()
    {
        var now = new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);
        var invoice = Invoice.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            500m,
            "INV-2026-ABC123",
            now);

        invoice.PlatformFee.Should().Be(25m);
        invoice.TotalAmount.Should().Be(525m);
        invoice.Status.Should().Be(InvoiceStatus.Unpaid);
    }

    [Fact]
    public void EscrowStateTransitions_ValidSequence_ShouldSucceed_AndInvalidSequence_ShouldThrow()
    {
        var now = new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);
        var invoice = Invoice.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            200m,
            "INV-2026-XYZ999",
            now);

        var shipment = Shipment.Create(invoice.Id, "Nova Poshta", "NP-123456", "Pack safely", now);
        var shipBeforePay = () => invoice.MarkShipped(shipment);
        shipBeforePay.Should().Throw<DomainException>();

        invoice.MarkPaidInEscrow(now.AddMinutes(5));
        invoice.Status.Should().Be(InvoiceStatus.PaidInEscrow);

        var confirmBeforeShip = () => invoice.MarkCompleted(now.AddMinutes(10));
        confirmBeforeShip.Should().Throw<DomainException>();

        invoice.MarkShipped(shipment);
        invoice.Status.Should().Be(InvoiceStatus.Shipped);

        invoice.MarkCompleted(now.AddHours(2));
        invoice.Status.Should().Be(InvoiceStatus.Completed);
        invoice.CompletedAt.Should().Be(now.AddHours(2));
        invoice.Shipment!.DeliveredAt.Should().Be(now.AddHours(2));
    }
}
