namespace BuildingBlocks.Infrastructure.Options;

/// <summary>
/// Strongly-typed JWT authentication settings shared across CoreApi and NotificationService.
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public required string Secret { get; init; }
    public required string Issuer { get; init; }
    public required string Audience { get; init; }
    public int ExpirationMinutes { get; init; } = 60;
}

/// <summary>
/// Strongly-typed RabbitMQ connection and exchange settings.
/// </summary>
public sealed class RabbitMqOptions
{
    public const string SectionName = "RabbitMq";

    public string HostName { get; init; } = "localhost";
    public int Port { get; init; } = 5672;
    public string UserName { get; init; } = "auction";
    public string Password { get; init; } = "auction_dev_pwd";
    public string ExchangeName { get; init; } = "auction.events";
}
