using System.Text;
using System.Text.Json;
using BuildingBlocks.Contracts.Events;
using BuildingBlocks.Infrastructure.Options;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Options;
using NotificationService.Hubs;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace NotificationService.Services;

/// <summary>
/// Consumes RabbitMQ auction events and fans them out to SignalR lot and user groups.
/// </summary>
public sealed class RabbitMqNotificationConsumer : BackgroundService
{
    private const string QueueName = "notification.events";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly RabbitMqOptions _options;
    private readonly IHubContext<AuctionHub> _hubContext;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<RabbitMqNotificationConsumer> _logger;

    public RabbitMqNotificationConsumer(
        IOptions<RabbitMqOptions> options,
        IHubContext<AuctionHub> hubContext,
        TimeProvider timeProvider,
        ILogger<RabbitMqNotificationConsumer> logger)
    {
        _options = options.Value;
        _hubContext = hubContext;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ConsumeLoopAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "RabbitMQ consumer disconnected; retrying in 3 seconds.");
                await Task.Delay(TimeSpan.FromSeconds(3), stoppingToken);
            }
        }
    }

    private async Task ConsumeLoopAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = _options.HostName,
            Port = _options.Port,
            UserName = _options.UserName,
            Password = _options.Password
        };

        await using var connection = await factory.CreateConnectionAsync(stoppingToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

        await channel.ExchangeDeclareAsync(
            exchange: _options.ExchangeName,
            type: ExchangeType.Topic,
            durable: true,
            autoDelete: false,
            cancellationToken: stoppingToken);

        await channel.QueueDeclareAsync(
            queue: QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            cancellationToken: stoppingToken);

        await channel.QueueBindAsync(
            queue: QueueName,
            exchange: _options.ExchangeName,
            routingKey: "#",
            cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            try
            {
                var json = Encoding.UTF8.GetString(ea.Body.Span);
                await DispatchEventAsync(ea.RoutingKey, json, stoppingToken);
                await channel.BasicAckAsync(ea.DeliveryTag, false, stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process RabbitMQ message {RoutingKey}", ea.RoutingKey);
                await channel.BasicNackAsync(ea.DeliveryTag, false, requeue: false, cancellationToken: stoppingToken);
            }
        };

        await channel.BasicConsumeAsync(
            queue: QueueName,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);
    }

    private async Task DispatchEventAsync(string routingKey, string json, CancellationToken ct)
    {
        var serverTime = _timeProvider.GetUtcNow();

        switch (routingKey)
        {
            case "bid.placed":
            {
                var evt = JsonSerializer.Deserialize<BidPlacedEvent>(json, JsonOptions);
                if (evt is null) return;

                var lotGroup = $"lot:{evt.LotId:D}";
                await _hubContext.Clients.Group(lotGroup).SendAsync("BidPlaced", new
                {
                    evt.LotId,
                    evt.CurrentPrice,
                    evt.MinNextBid,
                    evt.BidsCount,
                    evt.MaskedBidder,
                    evt.IsAutoBid,
                    evt.EndsAt,
                    evt.Extended,
                    ServerTimeUtc = serverTime
                }, ct);

                if (evt.Extended)
                {
                    await _hubContext.Clients.Group(lotGroup).SendAsync("AuctionExtended", new
                    {
                        evt.LotId,
                        NewEndsAt = evt.EndsAt,
                        ServerTimeUtc = serverTime
                    }, ct);
                }
                break;
            }

            case "bid.outbid":
            {
                var evt = JsonSerializer.Deserialize<OutbidEvent>(json, JsonOptions);
                if (evt is null) return;

                await _hubContext.Clients.Group($"user:{evt.OutbidUserId:D}").SendAsync("OutbidNotification", new
                {
                    evt.LotId,
                    evt.LotTitle,
                    evt.NewPrice,
                    ServerTimeUtc = serverTime
                }, ct);
                break;
            }

            case "auction.ended":
            {
                var evt = JsonSerializer.Deserialize<AuctionEndedEvent>(json, JsonOptions);
                if (evt is null) return;

                var payload = new
                {
                    evt.LotId,
                    evt.Status,
                    evt.FinalPrice,
                    evt.WinnerMasked
                };

                await _hubContext.Clients.Group($"lot:{evt.LotId:D}").SendAsync("AuctionEnded", payload, ct);
                await _hubContext.Clients.Group($"user:{evt.SellerId:D}").SendAsync("AuctionEnded", payload, ct);
                break;
            }

            case "invoice.created":
            {
                var evt = JsonSerializer.Deserialize<InvoiceCreatedEvent>(json, JsonOptions);
                if (evt is null) return;

                await _hubContext.Clients.Group($"user:{evt.BuyerId:D}").SendAsync("InvoiceCreated", new
                {
                    evt.InvoiceId,
                    evt.LotId,
                    evt.LotTitle,
                    evt.TotalAmount
                }, ct);
                break;
            }
        }
    }
}
