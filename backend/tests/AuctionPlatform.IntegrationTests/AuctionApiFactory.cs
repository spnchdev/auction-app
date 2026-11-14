using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Testcontainers.PostgreSql;

namespace AuctionPlatform.IntegrationTests;

public sealed class AuctionApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .WithDatabase("auction_test")
        .WithUsername("auction")
        .WithPassword("auction_test_pwd")
        .Build();

    public async Task InitializeAsync()
        => await _postgres.StartAsync();

    public new async Task DisposeAsync()
        => await _postgres.DisposeAsync();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = _postgres.GetConnectionString(),
                ["Jwt:Secret"] = "INTEGRATION_TEST_SECRET_KEY_AT_LEAST_32_CHARS_2026",
                ["Jwt:Issuer"] = "AuctionPlatform",
                ["Jwt:Audience"] = "AuctionPlatformClients",
                ["RabbitMq:HostName"] = "localhost"
            });
        });
    }
}
