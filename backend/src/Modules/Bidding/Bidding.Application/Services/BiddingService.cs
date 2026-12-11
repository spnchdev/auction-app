using Bidding.Application.Abstractions;
using Bidding.Contracts;
using Bidding.Domain;
using Billing.Contracts;
using BuildingBlocks.Contracts.Events;
using BuildingBlocks.Domain;
using Catalog.Contracts;
using FluentValidation;
using Identity.Contracts;

namespace Bidding.Application.Services;

/// <summary>
/// Coordinates manual bidding, Proxy Bidding, Soft Close, Buy-Now, wallet holds, and RabbitMQ events.
/// </summary>
public sealed class BiddingService
{
    private readonly IBiddingRepository _repository;
    private readonly ICatalogLotContract _catalog;
    private readonly IWalletHoldService _walletHold;
    private readonly IBillingInvoiceContract _billing;
    private readonly IEventBus _eventBus;
    private readonly IValidator<PlaceBidRequest> _bidValidator;
    private readonly IValidator<PlaceProxyBidRequest> _proxyValidator;
    private readonly TimeProvider _timeProvider;

    public BiddingService(
        IBiddingRepository repository,
        ICatalogLotContract catalog,
        IWalletHoldService walletHold,
        IBillingInvoiceContract billing,
        IEventBus eventBus,
        IValidator<PlaceBidRequest> bidValidator,
        IValidator<PlaceProxyBidRequest> proxyValidator,
        TimeProvider timeProvider)
    {
        _repository = repository;
        _catalog = catalog;
        _walletHold = walletHold;
        _billing = billing;
        _eventBus = eventBus;
        _bidValidator = bidValidator;
        _proxyValidator = proxyValidator;
        _timeProvider = timeProvider;
    }

    public async Task<PlaceBidResponse> PlaceManualBidAsync(
        Guid lotId,
        Guid bidderId,
        PlaceBidRequest request,
        CancellationToken ct = default)
    {
        await _bidValidator.ValidateAndThrowAsync(request, ct);

        var now = _timeProvider.GetUtcNow();
        var lot = await LoadActiveLotForBiddingAsync(lotId, bidderId, now, ct);

        var previousLeaderId = lot.CurrentWinnerId;
        var previousLeaderProxy = previousLeaderId.HasValue
            ? await _repository.GetActiveProxyForUserOnLotAsync(lotId, previousLeaderId.Value, ct)
            : null;

        var resolution = ProxyBiddingEngine.ResolveManualBid(
            lot.StartPrice,
            lot.BidStep,
            lot.CurrentPrice,
            previousLeaderId,
            previousLeaderProxy?.MaxAmount,
            bidderId,
            request.Amount);

        var (newEndsAt, extended) = SoftClosePolicy.Evaluate(lot.SoftCloseEnabled, lot.EndsAt, now);

        await _walletHold.HoldFundsAsync(bidderId, request.Amount, lotId, ct);
        LotSnapshotDto updatedLot;
        try
        {
            updatedLot = await _catalog.UpdateLotForBidAsync(
                lotId,
                lot.Version,
                resolution.NewWinnerId,
                resolution.NewPrice,
                resolution.BidsToRecord.Count,
                extended ? newEndsAt : null,
                ct);
        }
        catch
        {
            await _walletHold.ReleaseFundsAsync(bidderId, request.Amount, lotId, ct);
            throw;
        }

        var bidEntities = resolution.BidsToRecord
            .Select(b => Bid.Create(lotId, b.BidderId, b.Amount, b.IsAutoBid, now))
            .ToList();

        await _repository.AddBidsAsync(bidEntities, ct);
        var previousLeaderHold = previousLeaderProxy?.HeldAmount ?? lot.CurrentPrice;
        if (resolution.DeactivateLeaderProxy && previousLeaderProxy is not null)
        {
            previousLeaderProxy.Deactivate(now);
        }
        await _repository.SaveChangesAsync(ct);

        if (!resolution.BidderKeepsHold)
        {
            await _walletHold.ReleaseFundsAsync(bidderId, request.Amount, lotId, ct);
        }
        else if (previousLeaderId.HasValue)
        {
            await _walletHold.ReleaseFundsAsync(previousLeaderId.Value, previousLeaderHold, lotId, ct);
        }

        await PublishBidEventsAsync(updatedLot, resolution.NewWinnerId, bidEntities[^1].IsAutoBid, extended, resolution.OutbidUserId, now, ct);

        return new PlaceBidResponse(
            bidEntities[0].Id,
            lotId,
            updatedLot.CurrentPrice,
            resolution.NewWinnerId,
            updatedLot.EndsAt,
            extended,
            updatedLot.BidsCount);
    }

    public async Task<PlaceProxyBidResponse> PlaceProxyBidAsync(
        Guid lotId,
        Guid bidderId,
        PlaceProxyBidRequest request,
        CancellationToken ct = default)
    {
        await _proxyValidator.ValidateAndThrowAsync(request, ct);

        var now = _timeProvider.GetUtcNow();
        var lot = await LoadActiveLotForBiddingAsync(lotId, bidderId, now, ct);

        var previousLeaderId = lot.CurrentWinnerId;
        var previousLeaderProxy = previousLeaderId.HasValue
            ? await _repository.GetActiveProxyForUserOnLotAsync(lotId, previousLeaderId.Value, ct)
            : null;

        var resolution = ProxyBiddingEngine.ResolveProxyBid(
            lot.StartPrice,
            lot.BidStep,
            lot.CurrentPrice,
            previousLeaderId,
            previousLeaderProxy?.MaxAmount,
            bidderId,
            request.MaxAmount);

        if (resolution.IsLeaderLimitIncreaseOnly)
        {
            var previousHold = previousLeaderProxy?.HeldAmount ?? lot.CurrentPrice;
            var delta = request.MaxAmount - previousHold;
            if (delta > 0)
            {
                await _walletHold.HoldFundsAsync(bidderId, delta, lotId, ct);
            }

            try
            {
                await _catalog.EnsureLotStillActiveAndLeadingAsync(lotId, lot.Version, bidderId, ct);
            }
            catch
            {
                if (delta > 0)
                {
                    await _walletHold.ReleaseFundsAsync(bidderId, delta, lotId, ct);
                }
                throw;
            }

            if (previousLeaderProxy is not null)
            {
                previousLeaderProxy.UpdateLimit(request.MaxAmount, now);
            }
            else
            {
                previousLeaderProxy = ProxyBid.Create(lotId, bidderId, request.MaxAmount, request.MaxAmount, true, now);
                await _repository.AddProxyBidAsync(previousLeaderProxy, ct);
            }

            await _repository.SaveChangesAsync(ct);

            return new PlaceProxyBidResponse(
                previousLeaderProxy.Id,
                lotId,
                request.MaxAmount,
                lot.CurrentPrice,
                IsLeading: true,
                lot.EndsAt,
                Extended: false);
        }

        var (newEndsAt, extended) = SoftClosePolicy.Evaluate(lot.SoftCloseEnabled, lot.EndsAt, now);
        var previousLeaderHold = previousLeaderProxy?.HeldAmount ?? lot.CurrentPrice;

        await _walletHold.HoldFundsAsync(bidderId, request.MaxAmount, lotId, ct);
        LotSnapshotDto updatedLot;
        try
        {
            updatedLot = await _catalog.UpdateLotForBidAsync(
                lotId,
                lot.Version,
                resolution.NewWinnerId,
                resolution.NewPrice,
                resolution.BidsToRecord.Count,
                extended ? newEndsAt : null,
                ct);
        }
        catch
        {
            await _walletHold.ReleaseFundsAsync(bidderId, request.MaxAmount, lotId, ct);
            throw;
        }

        var bidEntities = resolution.BidsToRecord
            .Select(b => Bid.Create(lotId, b.BidderId, b.Amount, b.IsAutoBid, now))
            .ToList();

        var challengerProxy = ProxyBid.Create(
            lotId,
            bidderId,
            request.MaxAmount,
            resolution.ChallengerProxyActive ? request.MaxAmount : 0m,
            resolution.ChallengerProxyActive,
            now);

        await _repository.AddBidsAsync(bidEntities, ct);
        await _repository.AddProxyBidAsync(challengerProxy, ct);

        if (resolution.DeactivateLeaderProxy && previousLeaderProxy is not null)
        {
            previousLeaderProxy.Deactivate(now);
        }

        await _repository.SaveChangesAsync(ct);

        if (!resolution.ChallengerProxyActive)
        {
            await _walletHold.ReleaseFundsAsync(bidderId, request.MaxAmount, lotId, ct);
        }
        else if (previousLeaderId.HasValue)
        {
            await _walletHold.ReleaseFundsAsync(previousLeaderId.Value, previousLeaderHold, lotId, ct);
        }

        await PublishBidEventsAsync(updatedLot, resolution.NewWinnerId, true, extended, resolution.OutbidUserId, now, ct);

        return new PlaceProxyBidResponse(
            challengerProxy.Id,
            lotId,
            request.MaxAmount,
            updatedLot.CurrentPrice,
            IsLeading: resolution.NewWinnerId == bidderId,
            updatedLot.EndsAt,
            extended);
    }

    public async Task<BuyNowResponse> BuyNowAsync(
        Guid lotId,
        Guid buyerId,
        CancellationToken ct = default)
    {
        var now = _timeProvider.GetUtcNow();
        var lot = await LoadActiveLotForBiddingAsync(lotId, buyerId, now, ct);

        if (!lot.BuyNowPrice.HasValue || lot.CurrentPrice >= lot.BuyNowPrice.Value)
        {
            throw new DomainException(
                "Buy-Now is not available for this lot.",
                ErrorCodes.AuctionNotActive,
                400);
        }

        var buyNowPrice = lot.BuyNowPrice.Value;
        var previousLeaderId = lot.CurrentWinnerId;
        var activeProxies = await _repository.GetActiveProxiesForLotAsync(lotId, ct);
        var previousLeaderProxy = previousLeaderId.HasValue
            ? activeProxies.FirstOrDefault(p => p.BidderId == previousLeaderId.Value)
            : null;

        var previousLeaderHold = previousLeaderProxy?.HeldAmount ?? lot.CurrentPrice;
        var holdToAcquire = previousLeaderId == buyerId
            ? Math.Max(0m, buyNowPrice - previousLeaderHold)
            : buyNowPrice;

        if (holdToAcquire > 0)
        {
            await _walletHold.HoldFundsAsync(buyerId, holdToAcquire, lotId, ct);
        }

        LotSnapshotDto soldLot;
        try
        {
            soldLot = await _catalog.MarkLotSoldByBuyNowAsync(lotId, lot.Version, buyerId, buyNowPrice, ct);
        }
        catch
        {
            if (holdToAcquire > 0)
            {
                await _walletHold.ReleaseFundsAsync(buyerId, holdToAcquire, lotId, ct);
            }
            throw;
        }

        foreach (var proxy in activeProxies)
        {
            proxy.Deactivate(now);
        }

        await _repository.AddBidsAsync([Bid.Create(lotId, buyerId, buyNowPrice, false, now)], ct);
        await _repository.SaveChangesAsync(ct);

        if (previousLeaderId.HasValue && previousLeaderId != buyerId)
        {
            await _walletHold.ReleaseFundsAsync(previousLeaderId.Value, previousLeaderHold, lotId, ct);
        }
        else if (previousLeaderId == buyerId && previousLeaderHold > buyNowPrice)
        {
            await _walletHold.ReleaseFundsAsync(buyerId, previousLeaderHold - buyNowPrice, lotId, ct);
        }

        var invoice = await _billing.CreateInvoiceForSoldLotAsync(
            soldLot.Id,
            soldLot.Title,
            buyerId,
            soldLot.SellerId,
            buyNowPrice,
            ct);

        var winnerMasked = await _walletHold.GetMaskedUserNameAsync(buyerId, ct);
        await _eventBus.PublishAsync("auction.ended", new AuctionEndedEvent
        {
            LotId = soldLot.Id,
            LotTitle = soldLot.Title,
            SellerId = soldLot.SellerId,
            WinnerId = buyerId,
            WinnerMasked = winnerMasked,
            Status = "Sold",
            FinalPrice = buyNowPrice,
            OccurredAtUtc = now
        }, ct);

        return new BuyNowResponse(lotId, "Sold", buyNowPrice, invoice.InvoiceId);
    }

    public async Task<IReadOnlyList<BidHistoryItemDto>> GetBidHistoryAsync(
        Guid lotId,
        int limit = 20,
        CancellationToken ct = default)
    {
        var clamped = Math.Clamp(limit, 1, 100);
        var bids = await _repository.GetRecentBidsForLotAsync(lotId, clamped, ct);
        var maskCache = new Dictionary<Guid, string>();
        var result = new List<BidHistoryItemDto>(bids.Count);

        foreach (var bid in bids)
        {
            if (!maskCache.TryGetValue(bid.BidderId, out var masked))
            {
                masked = await _walletHold.GetMaskedUserNameAsync(bid.BidderId, ct);
                maskCache[bid.BidderId] = masked;
            }

            result.Add(new BidHistoryItemDto(bid.Id, masked, bid.Amount, bid.IsAutoBid, bid.CreatedAt));
        }

        return result;
    }

    public async Task<IReadOnlyList<ActiveBidSummaryDto>> GetActiveBidsForUserAsync(
        Guid userId,
        CancellationToken ct = default)
    {
        var userBids = await _repository.GetBidsByUserAsync(userId, ct);
        var activeProxies = await _repository.GetActiveProxiesForUserAsync(userId, ct);

        var lotIds = userBids.Select(b => b.LotId)
            .Concat(activeProxies.Select(p => p.LotId))
            .Distinct()
            .ToList();

        if (lotIds.Count == 0)
        {
            return [];
        }

        var snapshots = await _catalog.GetLotSnapshotsAsync(lotIds, ct);
        var proxyByLot = activeProxies.ToDictionary(p => p.LotId, p => (decimal?)p.MaxAmount);

        return userBids
            .GroupBy(b => b.LotId)
            .Where(g => snapshots.TryGetValue(g.Key, out var snap) && snap.Status == "Active")
            .Select(g =>
            {
                var snap = snapshots[g.Key];
                var myHighest = g.Max(b => b.Amount);
                proxyByLot.TryGetValue(g.Key, out var myProxyMax);
                var status = snap.CurrentWinnerId == userId ? "Winning" : "Outbid";
                return new ActiveBidSummaryDto(
                    snap.Id,
                    snap.Title,
                    myHighest,
                    myProxyMax,
                    snap.CurrentPrice,
                    snap.EndsAt,
                    status);
            })
            .OrderBy(x => x.EndsAt)
            .ToList();
    }

    private async Task<LotSnapshotDto> LoadActiveLotForBiddingAsync(
        Guid lotId,
        Guid bidderId,
        DateTimeOffset now,
        CancellationToken ct)
    {
        var lot = await _catalog.GetLotSnapshotAsync(lotId, ct)
            ?? throw new DomainException("Lot not found.", ErrorCodes.NotFound, 404);

        if (lot.Status != "Active" || lot.EndsAt <= now)
        {
            throw new DomainException("This auction is not currently active.", ErrorCodes.AuctionNotActive, 400);
        }

        if (lot.SellerId == bidderId)
        {
            throw new DomainException("You cannot bid on your own lot.", ErrorCodes.CannotBidOwnLot, 400);
        }

        return lot;
    }

    private async Task PublishBidEventsAsync(
        LotSnapshotDto updatedLot,
        Guid winnerId,
        bool isAutoBid,
        bool extended,
        Guid? outbidUserId,
        DateTimeOffset now,
        CancellationToken ct)
    {
        var maskedBidder = await _walletHold.GetMaskedUserNameAsync(winnerId, ct);
        var minNextBid = updatedLot.CurrentPrice + updatedLot.BidStep;

        await _eventBus.PublishAsync("bid.placed", new BidPlacedEvent
        {
            LotId = updatedLot.Id,
            LotTitle = updatedLot.Title,
            CurrentPrice = updatedLot.CurrentPrice,
            MinNextBid = minNextBid,
            BidsCount = updatedLot.BidsCount,
            WinnerId = winnerId,
            MaskedBidder = maskedBidder,
            IsAutoBid = isAutoBid,
            EndsAt = updatedLot.EndsAt,
            Extended = extended,
            OccurredAtUtc = now
        }, ct);

        if (outbidUserId.HasValue)
        {
            await _eventBus.PublishAsync("bid.outbid", new OutbidEvent
            {
                LotId = updatedLot.Id,
                LotTitle = updatedLot.Title,
                OutbidUserId = outbidUserId.Value,
                NewPrice = updatedLot.CurrentPrice,
                OccurredAtUtc = now
            }, ct);
        }
    }
}
