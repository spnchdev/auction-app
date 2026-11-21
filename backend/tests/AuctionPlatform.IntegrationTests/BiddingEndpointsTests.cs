using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Bidding.Contracts;
using Catalog.Contracts;
using FluentAssertions;
using Identity.Contracts;

namespace AuctionPlatform.IntegrationTests;

[Collection(IntegrationTestCollection.Name)]
public sealed class BiddingEndpointsTests
{
    private readonly AuctionApiFactory _factory;

    public BiddingEndpointsTests(AuctionApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task ProxyBidding_WorkedTrace_ShouldUpdatePriceAndReleaseOutbidHold()
    {
        var seller = await CreateFundedUserAsync(0m);
        var alice = await CreateFundedUserAsync(500m);
        var bob = await CreateFundedUserAsync(500m);
        var charlie = await CreateFundedUserAsync(500m);

        var lot = await CreateActiveLotAsync(seller.Client, 100m, 10m, null, DateTimeOffset.UtcNow.AddHours(2));

        // 1. Alice sets proxy Max = 200 -> CurrentPrice = 100, Held = 200
        var aliceProxy = await alice.Client.PostAsJsonAsync($"/api/v1/lots/{lot.Id}/proxy-bids", new PlaceProxyBidRequest(200m));
        aliceProxy.StatusCode.Should().Be(HttpStatusCode.OK);
        var p1 = await aliceProxy.Content.ReadFromJsonAsync<PlaceProxyBidResponse>();
        p1!.CurrentPrice.Should().Be(100m);
        p1.IsLeading.Should().BeTrue();

        // 2. Bob bids 120 manually -> Alice auto-bids 130, Bob's hold is immediately released
        var bobBid = await bob.Client.PostAsJsonAsync($"/api/v1/lots/{lot.Id}/bids", new PlaceBidRequest(120m));
        bobBid.StatusCode.Should().Be(HttpStatusCode.OK);
        var b2 = await bobBid.Content.ReadFromJsonAsync<PlaceBidResponse>();
        b2!.CurrentPrice.Should().Be(130m);
        b2.CurrentWinnerId.Should().Be(alice.UserId);

        var bobProfile = await bob.Client.GetFromJsonAsync<ProfileDto>("/api/v1/profile");
        bobProfile!.HeldBalance.Should().Be(0m);
        bobProfile.Balance.Should().Be(500m);

        // 3. Charlie sets proxy Max = 250 -> wins at 210, Alice's $200 hold is released
        var charlieProxy = await charlie.Client.PostAsJsonAsync($"/api/v1/lots/{lot.Id}/proxy-bids", new PlaceProxyBidRequest(250m));
        charlieProxy.StatusCode.Should().Be(HttpStatusCode.OK);
        var p3 = await charlieProxy.Content.ReadFromJsonAsync<PlaceProxyBidResponse>();
        p3!.CurrentPrice.Should().Be(210m);
        p3.IsLeading.Should().BeTrue();

        var aliceProfile = await alice.Client.GetFromJsonAsync<ProfileDto>("/api/v1/profile");
        aliceProfile!.HeldBalance.Should().Be(0m);
        aliceProfile.Balance.Should().Be(500m);

        var charlieProfile = await charlie.Client.GetFromJsonAsync<ProfileDto>("/api/v1/profile");
        charlieProfile!.HeldBalance.Should().Be(250m);
        charlieProfile.Balance.Should().Be(250m);

        var history = await alice.Client.GetFromJsonAsync<List<BidHistoryItemDto>>($"/api/v1/lots/{lot.Id}/bids");
        history!.Should().HaveCount(5);

        var charlieActive = await charlie.Client.GetFromJsonAsync<List<ActiveBidSummaryDto>>("/api/v1/profile/active-bids");
        charlieActive!.Should().ContainSingle(x => x.LotId == lot.Id && x.Status == "Winning");
    }

    [Fact]
    public async Task SoftClose_And_BuyNow_ShouldExtendAndCloseCorrectly()
    {
        var seller = await CreateFundedUserAsync(0m);
        var buyer1 = await CreateFundedUserAsync(1000m);
        var buyer2 = await CreateFundedUserAsync(1000m);

        var endsAt = DateTimeOffset.UtcNow.AddMinutes(2);
        var lot = await CreateActiveLotAsync(seller.Client, 100m, 10m, 500m, endsAt);

        var bidRes = await buyer1.Client.PostAsJsonAsync($"/api/v1/lots/{lot.Id}/bids", new PlaceBidRequest(100m));
        bidRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var bid = await bidRes.Content.ReadFromJsonAsync<PlaceBidResponse>();
        bid!.Extended.Should().BeTrue();
        bid.EndsAt.Should().BeAfter(endsAt.AddMinutes(2));

        var buyNowRes = await buyer2.Client.PostAsync($"/api/v1/lots/{lot.Id}/buy-now", null);
        buyNowRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var sold = await buyNowRes.Content.ReadFromJsonAsync<BuyNowResponse>();
        sold!.Status.Should().Be("Sold");
        sold.FinalPrice.Should().Be(500m);

        var buyer1Profile = await buyer1.Client.GetFromJsonAsync<ProfileDto>("/api/v1/profile");
        buyer1Profile!.HeldBalance.Should().Be(0m);
        buyer1Profile.Balance.Should().Be(1000m);
    }

    [Fact]
    public async Task ConcurrentBidding_20SimultaneousBidders_ShouldAcceptOnlyOneAndPreventHoldLeak()
    {
        var seller = await CreateFundedUserAsync(0m);
        var lot = await CreateActiveLotAsync(seller.Client, 100m, 10m, null, DateTimeOffset.UtcNow.AddHours(2));

        var bidders = new List<(HttpClient Client, Guid UserId)>();
        for (var i = 0; i < 20; i++)
        {
            bidders.Add(await CreateFundedUserAsync(500m));
        }

        var tasks = bidders.Select(b =>
            b.Client.PostAsJsonAsync($"/api/v1/lots/{lot.Id}/bids", new PlaceBidRequest(100m)));

        var responses = await Task.WhenAll(tasks);

        var successes = responses.Where(r => r.StatusCode == HttpStatusCode.OK).ToList();
        var conflictsOrRejects = responses.Where(r =>
            r.StatusCode is HttpStatusCode.Conflict or HttpStatusCode.BadRequest).ToList();

        successes.Should().HaveCount(1);
        conflictsOrRejects.Should().HaveCount(19);

        var lotDetail = await seller.Client.GetFromJsonAsync<LotDetailDto>($"/api/v1/lots/{lot.Id}");
        lotDetail!.BidsCount.Should().Be(1);
        lotDetail.CurrentPrice.Should().Be(100m);

        var heldTotal = 0m;
        foreach (var bidder in bidders)
        {
            var profile = await bidder.Client.GetFromJsonAsync<ProfileDto>("/api/v1/profile");
            heldTotal += profile!.HeldBalance;
        }

        heldTotal.Should().Be(100m);
    }

    private async Task<(HttpClient Client, Guid UserId)> CreateFundedUserAsync(decimal deposit)
    {
        var client = _factory.CreateClient();
        var email = $"bidder_{Guid.NewGuid():N}@test.local";
        await client.PostAsJsonAsync("/api/v1/auth/register",
            new RegisterRequest(email, "StrongPass1", "Test Bidder"));
        var loginRes = await client.PostAsJsonAsync("/api/v1/auth/login",
            new LoginRequest(email, "StrongPass1"));
        var login = await loginRes.Content.ReadFromJsonAsync<LoginResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.AccessToken);

        if (deposit > 0)
        {
            await client.PostAsJsonAsync("/api/v1/profile/wallet/deposit", new DepositRequest(deposit));
        }

        return (client, login.User.Id);
    }

    private static async Task<LotDetailDto> CreateActiveLotAsync(
        HttpClient sellerClient,
        decimal startPrice,
        decimal bidStep,
        decimal? buyNowPrice,
        DateTimeOffset endsAt)
    {
        var categories = await sellerClient.GetFromJsonAsync<List<CategoryDto>>("/api/v1/categories");
        var res = await sellerClient.PostAsJsonAsync("/api/v1/lots", new CreateLotRequest(
            "Concurrent Bidding Test Lot",
            "Detailed lot description for automated bidding tests.",
            categories![0].Id,
            "New",
            null,
            startPrice,
            bidStep,
            null,
            buyNowPrice,
            null,
            endsAt,
            true));
        res.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await res.Content.ReadFromJsonAsync<LotDetailDto>())!;
    }
}
