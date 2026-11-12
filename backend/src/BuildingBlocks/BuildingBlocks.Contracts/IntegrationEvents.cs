namespace BuildingBlocks.Contracts.Events;

/// <summary>
/// Emitted when a bid is accepted on an active lot.
/// </summary>
public sealed record BidPlacedEvent
{
    public required Guid LotId { get; init; }
    public required string LotTitle { get; init; }
    public required decimal CurrentPrice { get; init; }
    public required decimal MinNextBid { get; init; }
    public required int BidsCount { get; init; }
    public required Guid WinnerId { get; init; }
    public required string MaskedBidder { get; init; }
    public required bool IsAutoBid { get; init; }
    public required DateTimeOffset EndsAt { get; init; }
    public required bool Extended { get; init; }
    public required DateTimeOffset OccurredAtUtc { get; init; }
}

/// <summary>
/// Emitted when a previous leader or proxy challenger is outbid.
/// </summary>
public sealed record OutbidEvent
{
    public required Guid LotId { get; init; }
    public required string LotTitle { get; init; }
    public required Guid OutbidUserId { get; init; }
    public required decimal NewPrice { get; init; }
    public required DateTimeOffset OccurredAtUtc { get; init; }
}

/// <summary>
/// Emitted when an auction closes (Sold or Unsold).
/// </summary>
public sealed record AuctionEndedEvent
{
    public required Guid LotId { get; init; }
    public required string LotTitle { get; init; }
    public required Guid SellerId { get; init; }
    public Guid? WinnerId { get; init; }
    public string? WinnerMasked { get; init; }
    public required string Status { get; init; }
    public decimal? FinalPrice { get; init; }
    public required DateTimeOffset OccurredAtUtc { get; init; }
}

/// <summary>
/// Emitted when an invoice is generated for a winning buyer.
/// </summary>
public sealed record InvoiceCreatedEvent
{
    public required Guid InvoiceId { get; init; }
    public required string InvoiceNumber { get; init; }
    public required Guid LotId { get; init; }
    public required string LotTitle { get; init; }
    public required Guid BuyerId { get; init; }
    public required decimal TotalAmount { get; init; }
    public required DateTimeOffset OccurredAtUtc { get; init; }
}
