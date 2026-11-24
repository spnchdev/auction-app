using Billing.Contracts;
using Billing.Infrastructure.Gateway;
using FluentAssertions;
using Microsoft.Extensions.Configuration;

namespace AuctionPlatform.UnitTests.Billing;

public sealed class SimulatedPaymentGatewayTests
{
    private sealed class FakeTimeProvider : TimeProvider
    {
        public override DateTimeOffset GetUtcNow()
            => new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);
    }

    private static SimulatedPaymentGatewayClient CreateClient()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["PaymentGateway:WebhookSecret"] = "UNIT_TEST_SECRET_2026"
            })
            .Build();
        return new SimulatedPaymentGatewayClient(config, new FakeTimeProvider());
    }

    [Fact]
    public async Task ChargeAsync_ValidVisa_ShouldReturnTokenAndVerifiableSignature()
    {
        var gateway = CreateClient();
        var invoiceId = Guid.NewGuid();

        var result = await gateway.ChargeAsync(
            invoiceId,
            525m,
            new PayInvoiceRequest("Test Buyer", "buyer@test.local", "4242 4242 4242 4242", "12/28", "123"));

        result.Succeeded.Should().BeTrue();
        result.GatewayToken.Should().StartWith("tok_sim_");
        result.ExternalTransactionId.Should().StartWith("tx_sim_");

        gateway.VerifyWebhookSignature(invoiceId, result.ExternalTransactionId, "Succeeded", result.WebhookSignature)
            .Should().BeTrue();

        gateway.VerifyWebhookSignature(invoiceId, result.ExternalTransactionId, "Succeeded", "tampered")
            .Should().BeFalse();
    }

    [Fact]
    public async Task ChargeAsync_InvalidLuhnOrExpiredCard_ShouldFailGracefully()
    {
        var gateway = CreateClient();
        var invoiceId = Guid.NewGuid();

        var badLuhn = await gateway.ChargeAsync(
            invoiceId,
            100m,
            new PayInvoiceRequest("Test Buyer", "buyer@test.local", "4242 4242 4242 4241", "12/28", "123"));
        badLuhn.Succeeded.Should().BeFalse();

        var expired = await gateway.ChargeAsync(
            invoiceId,
            100m,
            new PayInvoiceRequest("Test Buyer", "buyer@test.local", "4242 4242 4242 4242", "01/25", "123"));
        expired.Succeeded.Should().BeFalse();
    }
}
