using BuildingBlocks.Domain;

namespace Bidding.Domain;

/// <summary>
/// Pure domain engine resolving manual bids and automatic Proxy Bidding with tie-breaking.
/// </summary>
public static class ProxyBiddingEngine
{
    public static BidResolutionResult ResolveManualBid(
        decimal startPrice,
        decimal bidStep,
        decimal currentPrice,
        Guid? currentWinnerId,
        decimal? leaderProxyMax,
        Guid bidderId,
        decimal amount)
    {
        var minNextBid = currentWinnerId is null ? startPrice : currentPrice + bidStep;
        if (amount < minNextBid)
        {
            throw new DomainException(
                $"Minimum next bid is {minNextBid:F2}.",
                ErrorCodes.BidTooLow,
                400,
                new Dictionary<string, object?>
                {
                    ["currentPrice"] = currentPrice,
                    ["minNextBid"] = minNextBid
                });
        }

        if (currentWinnerId == bidderId)
        {
            throw new DomainException(
                "You are already the highest bidder on this lot.",
                ErrorCodes.AlreadyHighestBidder,
                400);
        }

        if (leaderProxyMax is null)
        {
            return new BidResolutionResult(
                bidderId,
                amount,
                [new GeneratedBid(bidderId, amount, false)],
                DeactivateLeaderProxy: false,
                OutbidUserId: currentWinnerId,
                BidderKeepsHold: true);
        }

        var leaderId = currentWinnerId!.Value;
        if (leaderProxyMax.Value >= amount + bidStep)
        {
            var counterPrice = Math.Min(leaderProxyMax.Value, amount + bidStep);
            return new BidResolutionResult(
                leaderId,
                counterPrice,
                [new GeneratedBid(bidderId, amount, false), new GeneratedBid(leaderId, counterPrice, true)],
                DeactivateLeaderProxy: false,
                OutbidUserId: bidderId,
                BidderKeepsHold: false);
        }

        if (amount <= leaderProxyMax.Value)
        {
            return new BidResolutionResult(
                leaderId,
                leaderProxyMax.Value,
                [new GeneratedBid(bidderId, amount, false), new GeneratedBid(leaderId, leaderProxyMax.Value, true)],
                DeactivateLeaderProxy: false,
                OutbidUserId: bidderId,
                BidderKeepsHold: false);
        }

        return new BidResolutionResult(
            bidderId,
            amount,
            [new GeneratedBid(bidderId, amount, false)],
            DeactivateLeaderProxy: true,
            OutbidUserId: leaderId,
            BidderKeepsHold: true);
    }

    public static ProxyResolutionResult ResolveProxyBid(
        decimal startPrice,
        decimal bidStep,
        decimal currentPrice,
        Guid? currentWinnerId,
        decimal? leaderProxyMax,
        Guid bidderId,
        decimal maxAmount)
    {
        if (currentWinnerId == bidderId)
        {
            var requiredAbove = leaderProxyMax.HasValue
                ? Math.Max(currentPrice, leaderProxyMax.Value)
                : currentPrice;

            if (maxAmount <= requiredAbove)
            {
                throw new DomainException(
                    $"New proxy limit must exceed {requiredAbove:F2}.",
                    ErrorCodes.BidTooLow,
                    400,
                    new Dictionary<string, object?>
                    {
                        ["currentPrice"] = currentPrice,
                        ["minNextBid"] = requiredAbove + bidStep
                    });
            }

            return new ProxyResolutionResult(
                bidderId,
                currentPrice,
                [],
                ChallengerProxyActive: true,
                DeactivateLeaderProxy: false,
                OutbidUserId: null,
                IsLeaderLimitIncreaseOnly: true);
        }

        var minNextBid = currentWinnerId is null ? startPrice : currentPrice + bidStep;
        if (maxAmount < minNextBid)
        {
            throw new DomainException(
                $"Minimum proxy limit is {minNextBid:F2}.",
                ErrorCodes.BidTooLow,
                400,
                new Dictionary<string, object?>
                {
                    ["currentPrice"] = currentPrice,
                    ["minNextBid"] = minNextBid
                });
        }

        if (currentWinnerId is null)
        {
            return new ProxyResolutionResult(
                bidderId,
                startPrice,
                [new GeneratedBid(bidderId, startPrice, true)],
                ChallengerProxyActive: true,
                DeactivateLeaderProxy: false,
                OutbidUserId: null,
                IsLeaderLimitIncreaseOnly: false);
        }

        var leaderId = currentWinnerId.Value;
        if (leaderProxyMax is null)
        {
            var newPrice = Math.Min(maxAmount, currentPrice + bidStep);
            return new ProxyResolutionResult(
                bidderId,
                newPrice,
                [new GeneratedBid(bidderId, newPrice, true)],
                ChallengerProxyActive: true,
                DeactivateLeaderProxy: false,
                OutbidUserId: leaderId,
                IsLeaderLimitIncreaseOnly: false);
        }

        if (maxAmount > leaderProxyMax.Value)
        {
            var newPrice = Math.Min(maxAmount, leaderProxyMax.Value + bidStep);
            return new ProxyResolutionResult(
                bidderId,
                newPrice,
                [new GeneratedBid(leaderId, leaderProxyMax.Value, true), new GeneratedBid(bidderId, newPrice, true)],
                ChallengerProxyActive: true,
                DeactivateLeaderProxy: true,
                OutbidUserId: leaderId,
                IsLeaderLimitIncreaseOnly: false);
        }

        var counterPrice = Math.Min(leaderProxyMax.Value, maxAmount + bidStep);
        if (maxAmount == leaderProxyMax.Value)
        {
            counterPrice = leaderProxyMax.Value;
        }

        return new ProxyResolutionResult(
            leaderId,
            counterPrice,
            [new GeneratedBid(bidderId, maxAmount, true), new GeneratedBid(leaderId, counterPrice, true)],
            ChallengerProxyActive: false,
            DeactivateLeaderProxy: false,
            OutbidUserId: bidderId,
            IsLeaderLimitIncreaseOnly: false);
    }
}

public sealed record GeneratedBid(Guid BidderId, decimal Amount, bool IsAutoBid);

public sealed record BidResolutionResult(
    Guid NewWinnerId,
    decimal NewPrice,
    IReadOnlyList<GeneratedBid> BidsToRecord,
    bool DeactivateLeaderProxy,
    Guid? OutbidUserId,
    bool BidderKeepsHold);

public sealed record ProxyResolutionResult(
    Guid NewWinnerId,
    decimal NewPrice,
    IReadOnlyList<GeneratedBid> BidsToRecord,
    bool ChallengerProxyActive,
    bool DeactivateLeaderProxy,
    Guid? OutbidUserId,
    bool IsLeaderLimitIncreaseOnly);
