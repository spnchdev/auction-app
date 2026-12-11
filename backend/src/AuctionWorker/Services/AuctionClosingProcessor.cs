using Bidding.Application.Abstractions;
using Billing.Contracts;
using BuildingBlocks.Contracts.Events;
using Catalog.Domain;
using Catalog.Infrastructure.Persistence;
using Identity.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AuctionWorker.Services;

/// <summary>
/// Activates scheduled lots and settles expired active lots into Sold/Unsold states and invoices.
/// </summary>
public sealed class AuctionClosingProcessor
{
    private readonly CatalogDbContext _catalogDb;
    private readonly IBiddingRepository _biddingRepository;
    private readonly IWalletHoldService _walletHold;
    private readonly IBillingInvoiceContract _billing;
    private readonly IEventBus _eventBus;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<AuctionClosingProcessor> _logger;

    public AuctionClosingProcessor(
        CatalogDbContext catalogDb,
        IBiddingRepository biddingRepository,
        IWalletHoldService walletHold,
        IBillingInvoiceContract billing,
        IEventBus eventBus,
        TimeProvider timeProvider,
        ILogger<AuctionClosingProcessor> logger)
    {
        _catalogDb = catalogDb;
        _biddingRepository = biddingRepository;
        _walletHold = walletHold;
        _billing = billing;
        _eventBus = eventBus;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<AuctionTickResult> ProcessPendingTransitionsAsync(CancellationToken ct = default)
    {
        var now = _timeProvider.GetUtcNow();

        var scheduledLots = await _catalogDb.Lots
            .Where(l => l.Status == LotStatus.Scheduled && l.StartsAt <= now)
            .ToListAsync(ct);

        foreach (var lot in scheduledLots)
        {
            lot.Activate();
        }

        if (scheduledLots.Count > 0)
        {
            await _catalogDb.SaveChangesAsync(ct);
        }

        var expiredLots = await _catalogDb.Lots
            .Where(l => l.Status == LotStatus.Active && l.EndsAt <= now)
            .ToListAsync(ct);

        var closedSold = 0;
        var closedUnsold = 0;

        foreach (var lot in expiredLots)
        {
            var isSold = lot.BidsCount > 0 &&
                         lot.CurrentWinnerId.HasValue &&
                         (!lot.ReservePrice.HasValue || lot.CurrentPrice >= lot.ReservePrice.Value);

            if (isSold)
            {
                var winnerId = lot.CurrentWinnerId!.Value;
                lot.MarkSold(winnerId, lot.CurrentPrice);

                if (!await TrySaveLotAsync(lot, ct))
                {
                    continue;
                }

                await SettleSoldLotAsync(lot, winnerId, now, ct);
                closedSold++;
            }
            else
            {
                lot.MarkUnsold();

                if (!await TrySaveLotAsync(lot, ct))
                {
                    continue;
                }

                await SettleUnsoldLotAsync(lot, now, ct);
                closedUnsold++;
            }
        }

        return new AuctionTickResult(scheduledLots.Count, closedSold, closedUnsold);
    }

    private async Task<bool> TrySaveLotAsync(Lot lot, CancellationToken ct)
    {
        try
        {
            await _catalogDb.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateConcurrencyException ex)
        {
            _logger.LogInformation(ex, "Concurrency conflict closing lot {LotId}; skipping.", lot.Id);
            _catalogDb.Entry(lot).State = EntityState.Detached;
            return false;
        }
    }

    private async Task SettleSoldLotAsync(Lot lot, Guid winnerId, DateTimeOffset now, CancellationToken ct)
    {
        var activeProxies = await _biddingRepository.GetActiveProxiesForLotAsync(lot.Id, ct);
        var winnerProxy = activeProxies.FirstOrDefault(p => p.BidderId == winnerId);
        var excessHold = winnerProxy is not null && winnerProxy.HeldAmount > lot.CurrentPrice
            ? winnerProxy.HeldAmount - lot.CurrentPrice
            : 0m;

        foreach (var proxy in activeProxies)
        {
            proxy.Deactivate(now);
        }

        if (activeProxies.Count > 0)
        {
            await _biddingRepository.SaveChangesAsync(ct);
        }

        if (excessHold > 0)
        {
            await _walletHold.ReleaseFundsAsync(winnerId, excessHold, lot.Id, ct);
        }

        await _billing.CreateInvoiceForSoldLotAsync(
            lot.Id,
            lot.Title,
            winnerId,
            lot.SellerId,
            lot.CurrentPrice,
            ct);

        var winnerMasked = await _walletHold.GetMaskedUserNameAsync(winnerId, ct);
        await _eventBus.PublishAsync("auction.ended", new AuctionEndedEvent
        {
            LotId = lot.Id,
            LotTitle = lot.Title,
            SellerId = lot.SellerId,
            WinnerId = winnerId,
            WinnerMasked = winnerMasked,
            Status = "Sold",
            FinalPrice = lot.CurrentPrice,
            OccurredAtUtc = now
        }, ct);
    }

    private async Task SettleUnsoldLotAsync(Lot lot, DateTimeOffset now, CancellationToken ct)
    {
        var activeProxies = await _biddingRepository.GetActiveProxiesForLotAsync(lot.Id, ct);

        if (lot.CurrentWinnerId.HasValue)
        {
            var leaderId = lot.CurrentWinnerId.Value;
            var leaderProxy = activeProxies.FirstOrDefault(p => p.BidderId == leaderId);
            var holdToRelease = leaderProxy?.HeldAmount ?? lot.CurrentPrice;

            if (holdToRelease > 0)
            {
                await _walletHold.ReleaseFundsAsync(leaderId, holdToRelease, lot.Id, ct);
            }
        }

        foreach (var proxy in activeProxies)
        {
            proxy.Deactivate(now);
        }

        if (activeProxies.Count > 0)
        {
            await _biddingRepository.SaveChangesAsync(ct);
        }

        await _eventBus.PublishAsync("auction.ended", new AuctionEndedEvent
        {
            LotId = lot.Id,
            LotTitle = lot.Title,
            SellerId = lot.SellerId,
            WinnerId = null,
            WinnerMasked = null,
            Status = "Unsold",
            FinalPrice = null,
            OccurredAtUtc = now
        }, ct);
    }
}

public sealed record AuctionTickResult(int ActivatedCount, int ClosedSoldCount, int ClosedUnsoldCount);
