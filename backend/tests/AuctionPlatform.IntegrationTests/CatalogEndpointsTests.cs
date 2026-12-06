using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using BuildingBlocks.Contracts;
using Catalog.Contracts;
using FluentAssertions;
using Identity.Contracts;

namespace AuctionPlatform.IntegrationTests;

[Collection(IntegrationTestCollection.Name)]
public sealed class CatalogEndpointsTests
{
    private readonly AuctionApiFactory _factory;

    public CatalogEndpointsTests(AuctionApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Categories_ShouldReturnSevenBilingualCategories()
    {
        var client = _factory.CreateClient();
        var categories = await client.GetFromJsonAsync<List<CategoryDto>>("/api/v1/categories");

        categories.Should().NotBeNull();
        categories!.Should().HaveCount(7);
        categories.Should().Contain(c => c.Slug == "electronics" && c.NameUk == "Електроніка");
    }

    [Fact]
    public async Task CreateLot_UploadValidAndInvalidImages_Search_HotLots_ShouldWork()
    {
        var sellerClient = await CreateAuthenticatedClientAsync();
        var otherClient = await CreateAuthenticatedClientAsync();

        var categories = await sellerClient.GetFromJsonAsync<List<CategoryDto>>("/api/v1/categories");
        var categoryId = categories![0].Id;

        var createRes = await sellerClient.PostAsJsonAsync("/api/v1/lots", new CreateLotRequest(
            "Vintage Nikon FM2 Film Camera",
            "Mechanical 35mm SLR camera tested and fully functional.",
            categoryId,
            "Vintage",
            new Dictionary<string, string> { ["Brand"] = "Nikon", ["Year"] = "1984" },
            250m,
            15m,
            400m,
            800m,
            null,
            DateTimeOffset.UtcNow.AddHours(6),
            true));

        createRes.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = await createRes.Content.ReadFromJsonAsync<LotDetailDto>();
        created.Should().NotBeNull();
        created!.Status.Should().Be("Active");

        // Valid PNG upload
        byte[] validPng = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D];
        using (var form = new MultipartFormDataContent())
        {
            var fileContent = new ByteArrayContent(validPng);
            form.Add(fileContent, "files", "camera.png");
            var uploadRes = await sellerClient.PostAsync($"/api/v1/lots/{created.Id}/images", form);
            uploadRes.StatusCode.Should().Be(HttpStatusCode.Created);
            var uploaded = await uploadRes.Content.ReadFromJsonAsync<List<LotImageDto>>();
            uploaded.Should().HaveCount(1);

            var staticFileRes = await sellerClient.GetAsync(uploaded![0].Url);
            staticFileRes.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        // Spoofed PNG upload -> 400 INVALID_FILE
        using (var spoofForm = new MultipartFormDataContent())
        {
            spoofForm.Add(new ByteArrayContent("not a png"u8.ToArray()), "files", "fake.png");
            var spoofRes = await sellerClient.PostAsync($"/api/v1/lots/{created.Id}/images", spoofForm);
            spoofRes.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        // Non-seller upload -> 403 FORBIDDEN
        using (var forbiddenForm = new MultipartFormDataContent())
        {
            forbiddenForm.Add(new ByteArrayContent(validPng), "files", "other.png");
            var forbiddenRes = await otherClient.PostAsync($"/api/v1/lots/{created.Id}/images", forbiddenForm);
            forbiddenRes.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        }

        // Detail endpoint increments viewsCount
        var detail = await sellerClient.GetFromJsonAsync<LotDetailDto>($"/api/v1/lots/{created.Id}");
        detail!.ViewsCount.Should().Be(1);
        detail.Images.Should().HaveCount(1);

        // Search & Hot Lots & Seller Profile Lots
        var searchResult = await sellerClient.GetFromJsonAsync<PagedResult<LotSummaryDto>>(
            "/api/v1/lots?search=Nikon&status=Active&sortBy=popularity");
        searchResult!.Items.Should().Contain(l => l.Id == created.Id);

        var hotResult = await sellerClient.GetFromJsonAsync<HotLotsResponse>("/api/v1/lots/hot?limit=4");
        hotResult!.Items.Should().Contain(l => l.Id == created.Id);

        var myLots = await sellerClient.GetFromJsonAsync<PagedResult<LotSummaryDto>>("/api/v1/profile/lots");
        myLots!.Items.Should().Contain(l => l.Id == created.Id);

        // Update lot (PUT /api/v1/lots/{id}) while 0 bids exist
        var updateRes = await sellerClient.PutAsJsonAsync($"/api/v1/lots/{created.Id}", new UpdateLotRequest(
            "Vintage Nikon FM2 + 50mm f/1.4",
            "Updated description with lens included and tested shutter speeds.",
            categoryId,
            "Vintage",
            new Dictionary<string, string> { ["Brand"] = "Nikon", ["Year"] = "1984" },
            300m,
            20m,
            450m,
            900m,
            null,
            DateTimeOffset.UtcNow.AddHours(8),
            true));
        updateRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated = await updateRes.Content.ReadFromJsonAsync<LotDetailDto>();
        updated!.Title.Should().Be("Vintage Nikon FM2 + 50mm f/1.4");
        updated.CurrentPrice.Should().Be(300m);

        // Delete uploaded image (DELETE /api/v1/lots/{id}/images/{imageId})
        var imageId = updated.Images[0].Id;
        var delImgRes = await sellerClient.DeleteAsync($"/api/v1/lots/{created.Id}/images/{imageId}");
        delImgRes.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Cancel lot (DELETE /api/v1/lots/{id}) while 0 bids exist
        var delLotRes = await sellerClient.DeleteAsync($"/api/v1/lots/{created.Id}");
        delLotRes.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var afterCancel = await sellerClient.GetFromJsonAsync<LotDetailDto>($"/api/v1/lots/{created.Id}?trackView=false");
        afterCancel!.Status.Should().Be("Cancelled");
    }

    private async Task<HttpClient> CreateAuthenticatedClientAsync()
    {
        var client = _factory.CreateClient();
        var email = $"seller_{Guid.NewGuid():N}@test.local";
        await client.PostAsJsonAsync("/api/v1/auth/register",
            new RegisterRequest(email, "StrongPass1", "Test Seller"));
        var loginRes = await client.PostAsJsonAsync("/api/v1/auth/login",
            new LoginRequest(email, "StrongPass1"));
        var login = await loginRes.Content.ReadFromJsonAsync<LoginResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.AccessToken);
        return client;
    }
}
