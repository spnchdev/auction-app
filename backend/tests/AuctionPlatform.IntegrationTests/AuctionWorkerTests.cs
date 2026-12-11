extern alias Worker;

using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Worker::AuctionWorker.Services;
using Bidding.Contracts;
using Billing.Contracts;
using Catalog.Contracts;
using Catalog.Infrastructure.Persistence;
using FluentAssertions;
using Identity.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AuctionPlatform.IntegrationTests;

[Collection(IntegrationTestCollection.Name)]
public sealed class AuctionWorkerTests
{
    private readonly AuctionApiFactory _factory;

    public AuctionWorkerTests(AuctionApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task ProcessPendingTransitions_ExpiredLotWithProxyBidMeetingReserve_ShouldMarkSoldReleaseExcessHoldAndCreateInvoice()
    {
        var seller = await CreateUserAsync(0m);
        var buyer = await CreateUserAsync(500m);

        var lot = await CreateLotAsync(seller.Client, 100m, 10m, reservePrice: 100m);

        var proxyRes = await buyer.Client.PostAsJsonAsync(
            $"/api/v1/lots/{lot.Id}/proxy-bids",
            new PlaceProxyBidRequest(300m));
        proxyRes.StatusCode.Should().Be(HttpStatusCode.OK);

        await ExpireLotAsync(lot.Id);

        var tick = await RunWorkerTickAsync();
        tick.ClosedSoldCount.Should().BeGreaterThanOrEqualTo(1);

        var updatedLot = await seller.Client.GetFromJsonAsync<LotDetailDto>($"/api/v1/lots/{lot.Id}");
        updatedLot!.Status.Should().Be("Sold");
        updatedLot.CurrentPrice.Should().Be(100m);

        var buyerProfile = await buyer.Client.GetFromJsonAsync<ProfileDto>("/api/v1/profile");
        buyerProfile!.HeldBalance.Should().Be(100m);
        buyerProfile.Balance.Should().Be(400m);

        var invoices = await buyer.Client.GetFromJsonAsync<List<InvoiceSummaryDto>>("/api/v1/invoices");
        invoices!.Should().ContainSingle(i => i.LotId == lot.Id && i.Status == "Unpaid" && i.TotalAmount == 105m);
    }

    [Fact]
    public async Task ProcessPendingTransitions_ExpiredLotBelowReserve_ShouldMarkUnsoldAndReleaseFullHold()
    {
        var seller = await CreateUserAsync(0m);
        var buyer = await CreateUserAsync(500m);

        var lot = await CreateLotAsync(seller.Client, 100m, 10m, reservePrice: 500m);

        var bidRes = await buyer.Client.PostAsJsonAsync(
            $"/api/v1/lots/{lot.Id}/bids",
            new PlaceBidRequest(100m));
        bidRes.StatusCode.Should().Be(HttpStatusCode.OK);

        await ExpireLotAsync(lot.Id);

        var tick = await RunWorkerTickAsync();
        tick.ClosedUnsoldCount.Should().BeGreaterThanOrEqualTo(1);

        var updatedLot = await seller.Client.GetFromJsonAsync<LotDetailDto>($"/api/v1/lots/{lot.Id}");
        updatedLot!.Status.Should().Be("Unsold");

        var buyerProfile = await buyer.Client.GetFromJsonAsync<ProfileDto>("/api/v1/profile");
        buyerProfile!.HeldBalance.Should().Be(0m);
        buyerProfile.Balance.Should().Be(500m);

        var invoices = await buyer.Client.GetFromJsonAsync<List<InvoiceSummaryDto>>("/api/v1/invoices");
        invoices!.Should().NotContain(i => i.LotId == lot.Id);
    }

    [Fact]
    public async Task ProcessPendingTransitions_ScheduledLotWhoseStartPassed_ShouldActivate()
    {
        var seller = await CreateUserAsync(0m);
        var categories = await seller.Client.GetFromJsonAsync<List<CategoryDto>>("/api/v1/categories");

        var createRes = await seller.Client.PostAsJsonAsync("/api/v1/lots", new CreateLotRequest(
            "Scheduled Activation Test Lot",
            "Starts in the future and should become Active once StartsAt passes.",
            categories![0].Id,
            "New",
            null,
            100m,
            10m,
            null,
            null,
            DateTimeOffset.UtcNow.AddHours(1),
            DateTimeOffset.UtcNow.AddHours(4),
            true));
        createRes.StatusCode.Should().Be(HttpStatusCode.Created);
        var lot = (await createRes.Content.ReadFromJsonAsync<LotDetailDto>())!;
        lot.Status.Should().Be("Scheduled");

        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var catalogDb = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
            var pastStart = DateTimeOffset.UtcNow.AddSeconds(-5);
            await catalogDb.Lots
                .Where(l => l.Id == lot.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(l => l.StartsAt, pastStart));
        }

        var tick = await RunWorkerTickAsync();
        tick.ActivatedCount.Should().BeGreaterThanOrEqualTo(1);

        var activated = await seller.Client.GetFromJsonAsync<LotDetailDto>($"/api/v1/lots/{lot.Id}?trackView=false");
        activated!.Status.Should().Be("Active");
    }

    private async Task ExpireLotAsync(Guid lotId)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var catalogDb = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        var past = DateTimeOffset.UtcNow.AddSeconds(-5);
        await catalogDb.Lots
            .Where(l => l.Id == lotId)
            .ExecuteUpdateAsync(s => s.SetProperty(l => l.EndsAt, past));
    }

    private async Task<AuctionTickResult> RunWorkerTickAsync()
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var processor = ActivatorUtilities.CreateInstance<AuctionClosingProcessor>(scope.ServiceProvider);
        return await processor.ProcessPendingTransitionsAsync();
    }

    private async Task<(HttpClient Client, Guid UserId)> CreateUserAsync(decimal deposit)
    {
        var client = _factory.CreateClient();
        var email = $"worker_{Guid.NewGuid():N}@test.local";
        await client.PostAsJsonAsync("/api/v1/auth/register",
            new RegisterRequest(email, "StrongPass1", "Worker User"));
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

    private static async Task<LotDetailDto> CreateLotAsync(
        HttpClient sellerClient,
        decimal startPrice,
        decimal bidStep,
        decimal? reservePrice)
    {
        var categories = await sellerClient.GetFromJsonAsync<List<CategoryDto>>("/api/v1/categories");
        var res = await sellerClient.PostAsJsonAsync("/api/v1/lots", new CreateLotRequest(
            "Worker Expiry Test Lot",
            "Detailed lot description for AuctionWorker automated settlement.",
            categories![0].Id,
            "New",
            null,
            startPrice,
            bidStep,
            reservePrice,
            null,
            null,
            DateTimeOffset.UtcNow.AddMinutes(5),
            SoftCloseEnabled: false));
        res.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await res.Content.ReadFromJsonAsync<LotDetailDto>())!;
    }
}
