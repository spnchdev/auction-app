using AuctionWorker.Services;

namespace AuctionWorker;

/// <summary>
/// Periodic background worker polling for scheduled and expired auctions every 5 seconds.
/// </summary>
public sealed class AuctionLifecycleWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AuctionLifecycleWorker> _logger;

    public AuctionLifecycleWorker(
        IServiceScopeFactory scopeFactory,
        IConfiguration configuration,
        ILogger<AuctionLifecycleWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _configuration = configuration;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var seconds = _configuration.GetValue("Worker:PollIntervalSeconds", 5);
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(Math.Max(1, seconds)));

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = _scopeFactory.CreateAsyncScope();
                var processor = scope.ServiceProvider.GetRequiredService<AuctionClosingProcessor>();
                var result = await processor.ProcessPendingTransitionsAsync(stoppingToken);

                if (result.ActivatedCount > 0 || result.ClosedSoldCount > 0 || result.ClosedUnsoldCount > 0)
                {
                    _logger.LogInformation(
                        "AuctionWorker tick: activated={Activated}, sold={Sold}, unsold={Unsold}",
                        result.ActivatedCount,
                        result.ClosedSoldCount,
                        result.ClosedUnsoldCount);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in AuctionLifecycleWorker tick.");
            }
        }
    }
}
