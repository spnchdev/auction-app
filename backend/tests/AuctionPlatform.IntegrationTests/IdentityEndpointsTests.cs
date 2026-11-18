using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Identity.Contracts;

namespace AuctionPlatform.IntegrationTests;

[Collection(IntegrationTestCollection.Name)]
public sealed class IdentityEndpointsTests
{
    private readonly HttpClient _client;

    public IdentityEndpointsTests(AuctionApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Register_Login_Profile_And_Deposit_ShouldSucceed()
    {
        var email = $"buyer_{Guid.NewGuid():N}@test.local";
        var registerRes = await _client.PostAsJsonAsync("/api/v1/auth/register",
            new RegisterRequest(email, "StrongPass1", "Test Buyer"));
        registerRes.StatusCode.Should().Be(HttpStatusCode.Created);

        var dupRes = await _client.PostAsJsonAsync("/api/v1/auth/register",
            new RegisterRequest(email, "StrongPass1", "Test Buyer"));
        dupRes.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var loginRes = await _client.PostAsJsonAsync("/api/v1/auth/login",
            new LoginRequest(email, "StrongPass1"));
        loginRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var login = await loginRes.Content.ReadFromJsonAsync<LoginResponse>();
        login.Should().NotBeNull();
        login!.AccessToken.Should().NotBeNullOrWhiteSpace();

        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.AccessToken);

        var depositRes = await _client.PostAsJsonAsync("/api/v1/profile/wallet/deposit", new DepositRequest(1000m));
        depositRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var balance = await depositRes.Content.ReadFromJsonAsync<WalletBalanceDto>();
        balance!.Balance.Should().Be(1000m);

        var profileRes = await _client.GetAsync("/api/v1/profile");
        profileRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var profile = await profileRes.Content.ReadFromJsonAsync<ProfileDto>();
        profile!.Balance.Should().Be(1000m);
        profile.Email.Should().Be(email);
    }

    [Fact]
    public async Task Register_WithWeakPassword_ShouldReturn400()
    {
        var res = await _client.PostAsJsonAsync("/api/v1/auth/register",
            new RegisterRequest("weak@test.local", "weak", "Weak User"));

        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
