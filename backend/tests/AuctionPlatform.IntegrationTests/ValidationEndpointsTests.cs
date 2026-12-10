using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Bidding.Contracts;
using Billing.Contracts;
using Catalog.Contracts;
using FluentAssertions;
using Identity.Contracts;

namespace AuctionPlatform.IntegrationTests;

[Collection(IntegrationTestCollection.Name)]
public sealed class ValidationEndpointsTests
{
    private readonly AuctionApiFactory _factory;

    public ValidationEndpointsTests(AuctionApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task QueryLots_WhenMinPriceExceedsMaxPrice_ShouldReturnValidationProblem()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/lots?minPrice=500&maxPrice=100");

        await AssertValidationProblemAsync(response, "MaxPrice");
    }

    [Fact]
    public async Task QueryLots_WhenStatusIsBogus_ShouldReturnValidationProblem()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/lots?status=Bogus");

        await AssertValidationProblemAsync(response, "Status");
    }

    [Fact]
    public async Task CreateLot_WhenItemConditionIsInvalidNumericValue_ShouldReturnValidationProblem()
    {
        var seller = await CreateUserClientAsync();
        var categoryId = await GetFirstCategoryIdAsync(seller);

        var response = await seller.PostAsJsonAsync("/api/v1/lots", new CreateLotRequest(
            "Invalid Condition Camera",
            "Testing that numeric item condition values are rejected cleanly.",
            categoryId,
            "999",
            null,
            100m,
            10m,
            null,
            null,
            null,
            DateTimeOffset.UtcNow.AddHours(2),
            true));

        await AssertValidationProblemAsync(response, "ItemCondition");
    }

    [Fact]
    public async Task CreateLot_WhenAttributesContainCaseInsensitiveDuplicates_ShouldReturnValidationProblem()
    {
        var seller = await CreateUserClientAsync();
        var categoryId = await GetFirstCategoryIdAsync(seller);

        var attributes = new Dictionary<string, string>
        {
            ["Brand"] = "Nikon",
            ["brand"] = "Sony"
        };

        var response = await seller.PostAsJsonAsync("/api/v1/lots", new CreateLotRequest(
            "Duplicate Attribute Camera",
            "Testing that case-insensitive duplicate attribute keys return 400 instead of 500.",
            categoryId,
            "Vintage",
            attributes,
            100m,
            10m,
            null,
            null,
            null,
            DateTimeOffset.UtcNow.AddHours(2),
            true));

        await AssertValidationProblemAsync(response, "Attributes");
    }

    [Fact]
    public async Task PayInvoice_WhenCardNumberFailsLuhnOrCardIsExpired_ShouldReturnValidationProblem()
    {
        var seller = await CreateUserClientAsync();
        var buyer = await CreateUserClientAsync(1000m);
        var categoryId = await GetFirstCategoryIdAsync(seller);

        var lotRes = await seller.PostAsJsonAsync("/api/v1/lots", new CreateLotRequest(
            "Validation Invoice Test Lot",
            "Buy-Now lot used to create a real invoice for payment validation tests.",
            categoryId,
            "LikeNew",
            null,
            100m,
            10m,
            null,
            400m,
            null,
            DateTimeOffset.UtcNow.AddHours(2),
            true));
        lotRes.StatusCode.Should().Be(HttpStatusCode.Created);
        var lot = (await lotRes.Content.ReadFromJsonAsync<LotDetailDto>())!;

        var buyNowRes = await buyer.PostAsync($"/api/v1/lots/{lot.Id}/buy-now", null);
        buyNowRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var buyNow = (await buyNowRes.Content.ReadFromJsonAsync<BuyNowResponse>())!;
        buyNow.InvoiceId.Should().NotBeNull();
        var invoiceId = buyNow.InvoiceId!.Value;

        var invalidLuhnRes = await buyer.PostAsJsonAsync(
            $"/api/v1/invoices/{invoiceId}/pay",
            new PayInvoiceRequest("Test Buyer", "buyer@test.local", "4242 4242 4242 4241", "12/28", "123"));
        await AssertValidationProblemAsync(invalidLuhnRes, "CardNumber");

        var expiredCardRes = await buyer.PostAsJsonAsync(
            $"/api/v1/invoices/{invoiceId}/pay",
            new PayInvoiceRequest("Test Buyer", "buyer@test.local", "4242 4242 4242 4242", "01/20", "123"));
        await AssertValidationProblemAsync(expiredCardRes, "Expiry");
    }

    private async Task<HttpClient> CreateUserClientAsync(decimal deposit = 0m)
    {
        var client = _factory.CreateClient();
        var email = $"validation_{Guid.NewGuid():N}@test.local";

        var registerRes = await client.PostAsJsonAsync("/api/v1/auth/register",
            new RegisterRequest(email, "StrongPass1", "Validation User"));
        registerRes.StatusCode.Should().Be(HttpStatusCode.Created);

        var loginRes = await client.PostAsJsonAsync("/api/v1/auth/login",
            new LoginRequest(email, "StrongPass1"));
        loginRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var login = (await loginRes.Content.ReadFromJsonAsync<LoginResponse>())!;

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.AccessToken);

        if (deposit > 0m)
        {
            var depositRes = await client.PostAsJsonAsync("/api/v1/profile/wallet/deposit", new DepositRequest(deposit));
            depositRes.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        return client;
    }

    private static async Task<Guid> GetFirstCategoryIdAsync(HttpClient client)
    {
        var categories = await client.GetFromJsonAsync<List<CategoryDto>>("/api/v1/categories");
        categories.Should().NotBeNullOrEmpty();
        return categories![0].Id;
    }

    private static async Task AssertValidationProblemAsync(HttpResponseMessage response, params string[] expectedErrorKeys)
    {
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");

        await using var stream = await response.Content.ReadAsStreamAsync();
        using var document = await JsonDocument.ParseAsync(stream);
        var root = document.RootElement;

        root.TryGetProperty("status", out var statusProp).Should().BeTrue();
        statusProp.GetInt32().Should().Be((int)HttpStatusCode.BadRequest);

        root.TryGetProperty("code", out var codeProp).Should().BeTrue();
        codeProp.GetString().Should().Be("VALIDATION_ERROR");

        root.TryGetProperty("errors", out var errorsProp).Should().BeTrue();
        errorsProp.ValueKind.Should().Be(JsonValueKind.Object);

        foreach (var key in expectedErrorKeys)
        {
            errorsProp.TryGetProperty(key, out var messages).Should().BeTrue(
                $"expected validation errors to contain '{key}', actual payload: {root}");
            messages.ValueKind.Should().Be(JsonValueKind.Array);
            messages.GetArrayLength().Should().BeGreaterThan(0);
        }
    }
}
