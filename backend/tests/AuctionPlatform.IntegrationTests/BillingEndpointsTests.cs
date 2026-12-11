using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Bidding.Contracts;
using Billing.Contracts;
using Catalog.Contracts;
using FluentAssertions;
using Identity.Contracts;

namespace AuctionPlatform.IntegrationTests;

[Collection(IntegrationTestCollection.Name)]
public sealed class BillingEndpointsTests
{
    private readonly AuctionApiFactory _factory;

    public BillingEndpointsTests(AuctionApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task EscrowLifecycle_BuyNow_Pay_Webhook_Ship_ConfirmDelivery_ShouldPaySeller()
    {
        var seller = await CreateUserAsync(0m);
        var buyer = await CreateUserAsync(1000m);

        var categories = await seller.Client.GetFromJsonAsync<List<CategoryDto>>("/api/v1/categories");
        var lotRes = await seller.Client.PostAsJsonAsync("/api/v1/lots", new CreateLotRequest(
            "Escrow Leica Lens",
            "Mint condition 50mm f/2 Summicron lens for escrow test.",
            categories![0].Id,
            "LikeNew",
            null,
            200m,
            20m,
            null,
            500m,
            null,
            DateTimeOffset.UtcNow.AddHours(3),
            true));
        lotRes.StatusCode.Should().Be(HttpStatusCode.Created);
        var lot = (await lotRes.Content.ReadFromJsonAsync<LotDetailDto>())!;

        // 1. Buy-Now creates invoice
        var buyNowRes = await buyer.Client.PostAsync($"/api/v1/lots/{lot.Id}/buy-now", null);
        buyNowRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var buyNow = (await buyNowRes.Content.ReadFromJsonAsync<BuyNowResponse>())!;
        buyNow.InvoiceId.Should().NotBeNull();
        var invoiceId = buyNow.InvoiceId.Value;

        var buyerInvoices = await buyer.Client.GetFromJsonAsync<List<InvoiceSummaryDto>>("/api/v1/invoices");
        buyerInvoices!.Should().ContainSingle(i => i.Id == invoiceId && i.TotalAmount == 525m && i.PlatformFee == 25m);

        // 2. Pay invoice via simulated gateway (tokenized + internal webhook -> PaidInEscrow)
        var payRes = await buyer.Client.PostAsJsonAsync(
            $"/api/v1/invoices/{invoiceId}/pay",
            new PayInvoiceRequest("Test Buyer", "buyer@test.local", "4242 4242 4242 4242", "12/28", "123"));
        payRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var paid = (await payRes.Content.ReadFromJsonAsync<PayInvoiceResponse>())!;
        paid.Status.Should().Be("PaidInEscrow");

        var buyerProfileAfterPay = await buyer.Client.GetFromJsonAsync<ProfileDto>("/api/v1/profile");
        buyerProfileAfterPay!.HeldBalance.Should().Be(0m);
        buyerProfileAfterPay.Balance.Should().Be(500m);

        // 3. Invalid webhook signature returns 401
        var badWebhook = await buyer.Client.PostAsJsonAsync("/api/v1/webhooks/payments",
            new PaymentWebhookRequest(invoiceId, paid.ExternalTransactionId, "Succeeded", "invalid-sig"));
        badWebhook.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        // 4. Seller ships
        var shipRes = await seller.Client.PostAsJsonAsync(
            $"/api/v1/invoices/{invoiceId}/ship",
            new ShipInvoiceRequest("Nova Poshta", "NP-204500112233"));
        shipRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var shipped = (await shipRes.Content.ReadFromJsonAsync<InvoiceDetailDto>())!;
        shipped.Status.Should().Be("Shipped");
        shipped.Shipment!.TrackingNumber.Should().Be("NP-204500112233");

        // 5. Buyer confirms delivery -> Completed + Seller receives $500 payout
        var confirmRes = await buyer.Client.PostAsync($"/api/v1/invoices/{invoiceId}/confirm-delivery", null);
        confirmRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var completed = (await confirmRes.Content.ReadFromJsonAsync<InvoiceDetailDto>())!;
        completed.Status.Should().Be("Completed");

        var sellerProfile = await seller.Client.GetFromJsonAsync<ProfileDto>("/api/v1/profile");
        sellerProfile!.Balance.Should().Be(500m);
    }

    [Fact]
    public async Task ConcurrentConfirmDelivery_10SimultaneousRequests_ShouldCreditSellerExactlyOnce()
    {
        var seller = await CreateUserAsync(0m);
        var buyer = await CreateUserAsync(1000m);

        var categories = await seller.Client.GetFromJsonAsync<List<CategoryDto>>("/api/v1/categories");
        var lotRes = await seller.Client.PostAsJsonAsync("/api/v1/lots", new CreateLotRequest(
            "Concurrent Escrow Payout Test Lot",
            "Testing xmin concurrency guard on invoice confirm-delivery.",
            categories![0].Id,
            "New",
            null,
            100m,
            10m,
            null,
            400m,
            null,
            DateTimeOffset.UtcNow.AddHours(2),
            true));
        var lot = (await lotRes.Content.ReadFromJsonAsync<LotDetailDto>())!;

        var buyNow = (await (await buyer.Client.PostAsync($"/api/v1/lots/{lot.Id}/buy-now", null))
            .Content.ReadFromJsonAsync<BuyNowResponse>())!;
        buyNow.InvoiceId.Should().NotBeNull();
        var invoiceId = buyNow.InvoiceId.Value;

        await buyer.Client.PostAsJsonAsync(
            $"/api/v1/invoices/{invoiceId}/pay",
            new PayInvoiceRequest("Test Buyer", "buyer@test.local", "4242 4242 4242 4242", "12/28", "123"));
        await seller.Client.PostAsJsonAsync(
            $"/api/v1/invoices/{invoiceId}/ship",
            new ShipInvoiceRequest("DHL", "DHL-999888777"));

        var tasks = Enumerable.Range(0, 10)
            .Select(_ => buyer.Client.PostAsync($"/api/v1/invoices/{invoiceId}/confirm-delivery", null));
        var responses = await Task.WhenAll(tasks);

        responses.Count(r => r.StatusCode == HttpStatusCode.OK).Should().Be(1);
        responses.Count(r => r.StatusCode is HttpStatusCode.Conflict or HttpStatusCode.BadRequest).Should().Be(9);

        var sellerProfile = await seller.Client.GetFromJsonAsync<ProfileDto>("/api/v1/profile");
        sellerProfile!.Balance.Should().Be(400m);
    }

    private async Task<(HttpClient Client, Guid UserId)> CreateUserAsync(decimal deposit)
    {
        var client = _factory.CreateClient();
        var email = $"escrow_{Guid.NewGuid():N}@test.local";
        await client.PostAsJsonAsync("/api/v1/auth/register",
            new RegisterRequest(email, "StrongPass1", "Escrow User"));
        var loginRes = await client.PostAsJsonAsync("/api/v1/auth/login",
            new LoginRequest(email, "StrongPass1"));
        var login = (await loginRes.Content.ReadFromJsonAsync<LoginResponse>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.AccessToken);

        if (deposit > 0)
        {
            await client.PostAsJsonAsync("/api/v1/profile/wallet/deposit", new DepositRequest(deposit));
        }

        return (client, login.User.Id);
    }
}
