namespace Bidding.Contracts;

public sealed record PlaceBidRequest(decimal Amount);

public sealed record PlaceBidResponse(
    Guid BidId,
    Guid LotId,
    decimal CurrentPrice,
    Guid CurrentWinnerId,
    DateTimeOffset EndsAt,
    bool Extended,
    int BidsCount);

public sealed record PlaceProxyBidRequest(decimal MaxAmount);

public sealed record PlaceProxyBidResponse(
    Guid ProxyBidId,
    Guid LotId,
    decimal MaxAmount,
    decimal CurrentPrice,
    bool IsLeading,
    DateTimeOffset EndsAt,
    bool Extended);

public sealed record BuyNowResponse(
    Guid LotId,
    string Status,
    decimal FinalPrice,
    Guid? InvoiceId);

public sealed record BidHistoryItemDto(
    Guid Id,
    string MaskedBidder,
    decimal Amount,
    bool IsAutoBid,
    DateTimeOffset CreatedAt);

public sealed record ActiveBidSummaryDto(
    Guid LotId,
    string LotTitle,
    decimal MyHighestBid,
    decimal? MyProxyMax,
    decimal CurrentPrice,
    DateTimeOffset EndsAt,
    string Status);
