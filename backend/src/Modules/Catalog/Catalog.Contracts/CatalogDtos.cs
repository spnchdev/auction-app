namespace Catalog.Contracts;

public sealed record CategoryDto(
    Guid Id,
    string Slug,
    string NameEn,
    string NameUk);

public sealed record LotImageDto(
    Guid Id,
    string Url,
    string ContentType,
    long SizeBytes,
    int SortOrder);

public sealed record LotSummaryDto(
    Guid Id,
    Guid CategoryId,
    string CategorySlug,
    string CategoryNameEn,
    string CategoryNameUk,
    string Title,
    string ItemCondition,
    decimal StartPrice,
    decimal CurrentPrice,
    decimal BidStep,
    decimal MinNextBid,
    decimal? BuyNowPrice,
    string Status,
    bool SoftCloseEnabled,
    int BidsCount,
    int ViewsCount,
    double PopularityScore,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    string? ThumbnailUrl);

public sealed record LotDetailDto(
    Guid Id,
    Guid SellerId,
    Guid CategoryId,
    string CategorySlug,
    string CategoryNameEn,
    string CategoryNameUk,
    Guid? CurrentWinnerId,
    string Title,
    string Description,
    string ItemCondition,
    IReadOnlyDictionary<string, string> Attributes,
    decimal StartPrice,
    decimal BidStep,
    decimal CurrentPrice,
    decimal MinNextBid,
    bool HasReservePrice,
    bool ReserveMet,
    decimal? BuyNowPrice,
    string Status,
    bool SoftCloseEnabled,
    int BidsCount,
    int ViewsCount,
    double PopularityScore,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset ServerTimeUtc,
    IReadOnlyList<LotImageDto> Images);

public sealed record HotLotsResponse(
    IReadOnlyList<LotSummaryDto> Items,
    DateTimeOffset ServerTimeUtc);

public sealed record CreateLotRequest(
    string Title,
    string Description,
    Guid CategoryId,
    string ItemCondition,
    Dictionary<string, string>? Attributes,
    decimal StartPrice,
    decimal BidStep,
    decimal? ReservePrice,
    decimal? BuyNowPrice,
    DateTimeOffset? StartsAt,
    DateTimeOffset EndsAt,
    bool SoftCloseEnabled = true);

public sealed record UpdateLotRequest(
    string Title,
    string Description,
    Guid CategoryId,
    string ItemCondition,
    Dictionary<string, string>? Attributes,
    decimal StartPrice,
    decimal BidStep,
    decimal? ReservePrice,
    decimal? BuyNowPrice,
    DateTimeOffset? StartsAt,
    DateTimeOffset EndsAt,
    bool SoftCloseEnabled = true);

public sealed record LotQueryParameters(
    string? Search,
    Guid? CategoryId,
    string? Status,
    decimal? MinPrice,
    decimal? MaxPrice,
    string? SortBy,
    int Page = 1,
    int PageSize = 12);

public sealed record UploadedImageFile(
    string OriginalFileName,
    string ContentType,
    long Length,
    Stream Content);
