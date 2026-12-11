using Catalog.Contracts;
using Catalog.Domain;

namespace Catalog.Application.Services;

internal static class LotMapper
{
    public static LotSummaryDto ToSummary(Lot lot)
    {
        var thumbnail = lot.Images
            .OrderBy(i => i.SortOrder)
            .Select(i => i.Url)
            .FirstOrDefault();

        return new LotSummaryDto(
            lot.Id,
            lot.CategoryId,
            lot.Category?.Slug ?? string.Empty,
            lot.Category?.NameEn ?? string.Empty,
            lot.Category?.NameUk ?? string.Empty,
            lot.Title,
            lot.ItemCondition.ToString(),
            lot.StartPrice,
            lot.CurrentPrice,
            lot.BidStep,
            lot.MinNextBid,
            lot.BuyNowPrice,
            lot.Status.ToString(),
            lot.SoftCloseEnabled,
            lot.BidsCount,
            lot.ViewsCount,
            lot.PopularityScore,
            lot.StartsAt,
            lot.EndsAt,
            thumbnail);
    }

    public static LotDetailDto ToDetail(Lot lot, DateTimeOffset serverTimeUtc)
    {
        var images = lot.Images
            .OrderBy(i => i.SortOrder)
            .Select(i => new LotImageDto(i.Id, i.Url, i.ContentType, i.SizeBytes, i.SortOrder))
            .ToList();

        return new LotDetailDto(
            lot.Id,
            lot.SellerId,
            lot.CategoryId,
            lot.Category?.Slug ?? string.Empty,
            lot.Category?.NameEn ?? string.Empty,
            lot.Category?.NameUk ?? string.Empty,
            lot.CurrentWinnerId,
            lot.Title,
            lot.Description,
            lot.ItemCondition.ToString(),
            lot.Attributes,
            lot.StartPrice,
            lot.BidStep,
            lot.CurrentPrice,
            lot.MinNextBid,
            lot.ReservePrice.HasValue,
            !lot.ReservePrice.HasValue || (lot.BidsCount > 0 && lot.CurrentPrice >= lot.ReservePrice.Value),
            lot.BuyNowPrice,
            lot.Status.ToString(),
            lot.SoftCloseEnabled,
            lot.BidsCount,
            lot.ViewsCount,
            lot.PopularityScore,
            lot.StartsAt,
            lot.EndsAt,
            lot.CreatedAt,
            serverTimeUtc,
            images);
    }
}
