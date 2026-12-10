using BuildingBlocks.Domain;

namespace Catalog.Domain;

/// <summary>
/// Auction lot aggregate root with PostgreSQL xmin optimistic concurrency token.
/// </summary>
public sealed class Lot : Entity
{
    private readonly List<LotImage> _images = [];

    public Guid SellerId { get; private set; }
    public Guid CategoryId { get; private set; }
    public Category? Category { get; private set; }
    public Guid? CurrentWinnerId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public ItemCondition ItemCondition { get; private set; }
    public Dictionary<string, string> Attributes { get; private set; } = new(StringComparer.OrdinalIgnoreCase);
    public decimal StartPrice { get; private set; }
    public decimal BidStep { get; private set; }
    public decimal CurrentPrice { get; private set; }
    public decimal? ReservePrice { get; private set; }
    public decimal? BuyNowPrice { get; private set; }
    public LotStatus Status { get; private set; }
    public bool SoftCloseEnabled { get; private set; }
    public int BidsCount { get; private set; }
    public int ViewsCount { get; private set; }
    public double PopularityScore { get; private set; }
    public DateTimeOffset StartsAt { get; private set; }
    public DateTimeOffset EndsAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public uint Version { get; private set; }
    public IReadOnlyCollection<LotImage> Images => _images;

    public decimal MinNextBid => CurrentWinnerId is null ? StartPrice : CurrentPrice + BidStep;

    private Lot()
    {
    }

    public static Lot Create(
        Guid sellerId,
        Guid categoryId,
        string title,
        string description,
        ItemCondition itemCondition,
        Dictionary<string, string>? attributes,
        decimal startPrice,
        decimal bidStep,
        decimal? reservePrice,
        decimal? buyNowPrice,
        DateTimeOffset? startsAt,
        DateTimeOffset endsAt,
        bool softCloseEnabled,
        DateTimeOffset now)
    {
        var effectiveStart = startsAt ?? now;
        var status = effectiveStart <= now ? LotStatus.Active : LotStatus.Scheduled;

        return new Lot
        {
            Id = Guid.NewGuid(),
            SellerId = sellerId,
            CategoryId = categoryId,
            Title = title.Trim(),
            Description = description.Trim(),
            ItemCondition = itemCondition,
            Attributes = attributes is null
                ? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                : new Dictionary<string, string>(attributes, StringComparer.OrdinalIgnoreCase),
            StartPrice = startPrice,
            BidStep = bidStep,
            CurrentPrice = startPrice,
            ReservePrice = reservePrice,
            BuyNowPrice = buyNowPrice,
            Status = status,
            SoftCloseEnabled = softCloseEnabled,
            BidsCount = 0,
            ViewsCount = 0,
            PopularityScore = PopularityScoreCalculator.Calculate(0, 0, endsAt, now),
            StartsAt = effectiveStart,
            EndsAt = endsAt,
            CreatedAt = now
        };
    }

    public void IncrementViews(DateTimeOffset now)
    {
        ViewsCount++;
        RecalculatePopularityScore(now);
    }

    public void RecalculatePopularityScore(DateTimeOffset now)
    {
        PopularityScore = PopularityScoreCalculator.Calculate(BidsCount, ViewsCount, EndsAt, now);
    }

    public void AddImage(LotImage image)
    {
        _images.Add(image);
    }

    public LotImage RemoveImage(Guid imageId)
    {
        var image = _images.FirstOrDefault(i => i.Id == imageId)
            ?? throw new DomainException("Image not found.", ErrorCodes.NotFound, 404);

        _images.Remove(image);
        return image;
    }

    public void UpdateDetails(
        Guid categoryId,
        string title,
        string description,
        ItemCondition itemCondition,
        Dictionary<string, string>? attributes,
        decimal startPrice,
        decimal bidStep,
        decimal? reservePrice,
        decimal? buyNowPrice,
        DateTimeOffset? startsAt,
        DateTimeOffset endsAt,
        bool softCloseEnabled,
        DateTimeOffset now)
    {
        if ((Status == LotStatus.Active && BidsCount > 0) ||
            Status is LotStatus.Ended or LotStatus.Sold or LotStatus.Unsold or LotStatus.Cancelled)
        {
            throw new DomainException(
                "Cannot edit a lot that already has bids or has ended.",
                ErrorCodes.AuctionNotActive,
                400);
        }

        var effectiveStartsAt = startsAt ?? StartsAt;
        if (endsAt < effectiveStartsAt.AddMinutes(1))
        {
            throw new DomainException(
                "End time must be at least 1 minute after start time.",
                ErrorCodes.ValidationError,
                400);
        }

        CategoryId = categoryId;
        Title = title.Trim();
        Description = description.Trim();
        ItemCondition = itemCondition;
        Attributes = attributes is null
            ? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, string>(attributes, StringComparer.OrdinalIgnoreCase);
        StartPrice = startPrice;
        BidStep = bidStep;
        CurrentPrice = startPrice;
        ReservePrice = reservePrice;
        BuyNowPrice = buyNowPrice;
        SoftCloseEnabled = softCloseEnabled;
        StartsAt = effectiveStartsAt;
        EndsAt = endsAt;
        Status = StartsAt <= now ? LotStatus.Active : LotStatus.Scheduled;
        RecalculatePopularityScore(now);
    }

    public void Activate()
    {
        if (Status == LotStatus.Scheduled)
        {
            Status = LotStatus.Active;
        }
    }

    public void Cancel()
    {
        if ((Status == LotStatus.Active && BidsCount > 0) ||
            Status is LotStatus.Ended or LotStatus.Sold or LotStatus.Unsold or LotStatus.Cancelled)
        {
            throw new DomainException(
                "Cannot cancel a lot that already has bids or has ended.",
                ErrorCodes.AuctionNotActive,
                400);
        }

        Status = LotStatus.Cancelled;
    }

    public void MarkSold(Guid winnerId, decimal finalPrice)
    {
        CurrentWinnerId = winnerId;
        CurrentPrice = finalPrice;
        Status = LotStatus.Sold;
    }

    public void ApplyBid(
        Guid winnerId,
        decimal newPrice,
        int bidsIncrement,
        DateTimeOffset? newEndsAt,
        DateTimeOffset now)
    {
        CurrentWinnerId = winnerId;
        CurrentPrice = newPrice;
        BidsCount += bidsIncrement;
        if (newEndsAt.HasValue)
        {
            EndsAt = newEndsAt.Value;
        }
        RecalculatePopularityScore(now);
    }

    public void MarkSoldByBuyNow(Guid buyerId, decimal buyNowPrice, DateTimeOffset now)
    {
        CurrentWinnerId = buyerId;
        CurrentPrice = buyNowPrice;
        BidsCount++;
        Status = LotStatus.Sold;
        EndsAt = now;
        RecalculatePopularityScore(now);
    }

    public void MarkUnsold()
    {
        Status = LotStatus.Unsold;
    }
}
