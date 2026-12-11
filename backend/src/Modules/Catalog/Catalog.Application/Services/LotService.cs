using BuildingBlocks.Contracts;
using BuildingBlocks.Domain;
using Catalog.Application.Abstractions;
using Catalog.Application.Validation;
using Catalog.Contracts;
using Catalog.Domain;
using FluentValidation;

namespace Catalog.Application.Services;

/// <summary>
/// Manages lot browsing, Hot Lots ranking, lot creation, and media uploads.
/// </summary>
public sealed class LotService
{
    private const int MaxImagesPerLot = 10;
    private static readonly HashSet<string> AllowedImageMimeTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg",
        "image/jpg",
        "image/png",
        "image/webp"
    };

    private readonly ICatalogRepository _repository;
    private readonly IImageStorageService _imageStorage;
    private readonly IValidator<LotQueryParameters> _queryValidator;
    private readonly IValidator<CreateLotRequest> _createValidator;
    private readonly IValidator<UpdateLotRequest> _updateValidator;
    private readonly TimeProvider _timeProvider;

    public LotService(
        ICatalogRepository repository,
        IImageStorageService imageStorage,
        IValidator<LotQueryParameters> queryValidator,
        IValidator<CreateLotRequest> createValidator,
        IValidator<UpdateLotRequest> updateValidator,
        TimeProvider timeProvider)
    {
        _repository = repository;
        _imageStorage = imageStorage;
        _queryValidator = queryValidator;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _timeProvider = timeProvider;
    }

    public async Task<PagedResult<LotSummaryDto>> QueryLotsAsync(
        LotQueryParameters query,
        CancellationToken ct = default)
    {
        await _queryValidator.ValidateAndThrowAsync(query, ct);

        var page = query.Page;
        var pageSize = query.PageSize;
        var normalizedQuery = query with { Page = page, PageSize = pageSize };

        var (items, totalCount) = await _repository.QueryLotsAsync(normalizedQuery, ct);

        return new PagedResult<LotSummaryDto>
        {
            Items = items.Select(LotMapper.ToSummary).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            ServerTimeUtc = _timeProvider.GetUtcNow()
        };
    }

    public async Task<HotLotsResponse> GetHotLotsAsync(int limit = 4, CancellationToken ct = default)
    {
        var clampedLimit = Math.Clamp(limit, 1, 50);
        var now = _timeProvider.GetUtcNow();
        var activeLots = await _repository.GetActiveLotsForHotRankingAsync(ct);

        var ranked = activeLots
            .OrderByDescending(l => PopularityScoreCalculator.Calculate(l.BidsCount, l.ViewsCount, l.EndsAt, now))
            .ThenBy(l => l.EndsAt)
            .Take(clampedLimit)
            .Select(l =>
            {
                l.RecalculatePopularityScore(now);
                return LotMapper.ToSummary(l);
            })
            .ToList();

        return new HotLotsResponse(ranked, now);
    }

    public async Task<LotDetailDto> GetLotByIdAsync(
        Guid id,
        bool trackView = true,
        CancellationToken ct = default)
    {
        if (trackView)
        {
            await _repository.IncrementViewsAsync(id, ct);
        }

        var lot = await _repository.GetLotReadOnlyAsync(id, ct)
            ?? throw new DomainException("Lot not found.", ErrorCodes.NotFound, 404);

        return LotMapper.ToDetail(lot, _timeProvider.GetUtcNow());
    }

    public async Task<LotDetailDto> CreateLotAsync(
        Guid sellerId,
        CreateLotRequest request,
        CancellationToken ct = default)
    {
        await _createValidator.ValidateAndThrowAsync(request, ct);

        if (!await _repository.CategoryExistsAsync(request.CategoryId, ct))
        {
            throw new DomainException("Category not found.", ErrorCodes.NotFound, 404);
        }

        var condition = Enum.Parse<ItemCondition>(request.ItemCondition, ignoreCase: true);
        var now = _timeProvider.GetUtcNow();

        var lot = Lot.Create(
            sellerId,
            request.CategoryId,
            request.Title,
            request.Description,
            condition,
            request.Attributes,
            request.StartPrice,
            request.BidStep,
            request.ReservePrice,
            request.BuyNowPrice,
            request.StartsAt,
            request.EndsAt,
            request.SoftCloseEnabled,
            now);

        await _repository.AddLotAsync(lot, ct);
        await _repository.SaveChangesAsync(ct);

        var reloaded = await _repository.GetLotReadOnlyAsync(lot.Id, ct) ?? lot;
        return LotMapper.ToDetail(reloaded, now);
    }

    public async Task<LotDetailDto> UpdateLotAsync(
        Guid lotId,
        Guid userId,
        UpdateLotRequest request,
        CancellationToken ct = default)
    {
        await _updateValidator.ValidateAndThrowAsync(request, ct);

        var lot = await _repository.GetLotForUpdateAsync(lotId, ct)
            ?? throw new DomainException("Lot not found.", ErrorCodes.NotFound, 404);

        if (lot.SellerId != userId)
        {
            throw new DomainException("Only the lot seller can update this lot.", ErrorCodes.Forbidden, 403);
        }

        if (!await _repository.CategoryExistsAsync(request.CategoryId, ct))
        {
            throw new DomainException("Category not found.", ErrorCodes.NotFound, 404);
        }

        var condition = Enum.Parse<ItemCondition>(request.ItemCondition, ignoreCase: true);
        var now = _timeProvider.GetUtcNow();

        lot.UpdateDetails(
            request.CategoryId,
            request.Title,
            request.Description,
            condition,
            request.Attributes,
            request.StartPrice,
            request.BidStep,
            request.ReservePrice,
            request.BuyNowPrice,
            request.StartsAt,
            request.EndsAt,
            request.SoftCloseEnabled,
            now);

        await _repository.SaveChangesAsync(ct);

        var reloaded = await _repository.GetLotReadOnlyAsync(lot.Id, ct) ?? lot;
        return LotMapper.ToDetail(reloaded, now);
    }

    public async Task CancelLotAsync(Guid lotId, Guid userId, CancellationToken ct = default)
    {
        var lot = await _repository.GetLotForUpdateAsync(lotId, ct)
            ?? throw new DomainException("Lot not found.", ErrorCodes.NotFound, 404);

        if (lot.SellerId != userId)
        {
            throw new DomainException("Only the lot seller can cancel this lot.", ErrorCodes.Forbidden, 403);
        }

        lot.Cancel();
        await _repository.SaveChangesAsync(ct);
    }

    public async Task DeleteImageAsync(Guid lotId, Guid imageId, Guid userId, CancellationToken ct = default)
    {
        var lot = await _repository.GetLotForUpdateAsync(lotId, ct)
            ?? throw new DomainException("Lot not found.", ErrorCodes.NotFound, 404);

        if (lot.SellerId != userId)
        {
            throw new DomainException("Only the lot seller can delete lot images.", ErrorCodes.Forbidden, 403);
        }

        EnsureLotMediaEditable(lot);

        var removed = lot.RemoveImage(imageId);
        await _repository.SaveChangesAsync(ct);
        await _imageStorage.DeleteLotImageAsync(lotId, removed.FileName, ct);
    }

    public async Task<IReadOnlyList<LotImageDto>> UploadImagesAsync(
        Guid lotId,
        Guid userId,
        IReadOnlyList<UploadedImageFile> files,
        CancellationToken ct = default)
    {
        if (files.Count == 0)
        {
            throw new DomainException("At least one image file is required.", ErrorCodes.InvalidFile, 400);
        }

        var lot = await _repository.GetLotForUpdateAsync(lotId, ct)
            ?? throw new DomainException("Lot not found.", ErrorCodes.NotFound, 404);

        if (lot.SellerId != userId)
        {
            throw new DomainException("Only the lot seller can upload images.", ErrorCodes.Forbidden, 403);
        }

        EnsureLotMediaEditable(lot);

        if (lot.Images.Count + files.Count > MaxImagesPerLot)
        {
            throw new DomainException(
                $"A lot can have at most {MaxImagesPerLot} images.",
                ErrorCodes.ValidationError,
                400);
        }

        var validated = new List<(UploadedImageFile File, ValidatedImageInfo Info)>(files.Count);
        foreach (var file in files)
        {
            if (!string.IsNullOrWhiteSpace(file.ContentType) &&
                !string.Equals(file.ContentType, "application/octet-stream", StringComparison.OrdinalIgnoreCase) &&
                !AllowedImageMimeTypes.Contains(file.ContentType.Trim()))
            {
                throw new DomainException(
                    $"Unsupported content type '{file.ContentType}'. Allowed: image/jpeg, image/png, image/webp.",
                    ErrorCodes.InvalidFile,
                    400);
            }

            var info = ImageMagicByteValidator.Validate(file.OriginalFileName, file.Length, file.Content);
            validated.Add((file, info));
        }

        var nextSortOrder = lot.Images.Count == 0
            ? 0
            : lot.Images.Max(i => i.SortOrder) + 1;

        var now = _timeProvider.GetUtcNow();
        var createdImages = new List<LotImage>(validated.Count);

        foreach (var (file, info) in validated)
        {
            var (fileName, publicUrl) = await _imageStorage.SaveLotImageAsync(
                lotId,
                info.NormalizedExtension,
                file.Content,
                ct);

            var image = LotImage.Create(
                lotId,
                fileName,
                publicUrl,
                info.ContentType,
                file.Length,
                nextSortOrder++,
                now);

            lot.AddImage(image);
            createdImages.Add(image);
        }

        await _repository.AddLotImagesAsync(createdImages, ct);
        await _repository.SaveChangesAsync(ct);

        return createdImages
            .Select(i => new LotImageDto(i.Id, i.Url, i.ContentType, i.SizeBytes, i.SortOrder))
            .ToList();
    }

    public async Task<PagedResult<LotSummaryDto>> GetSellerLotsAsync(
        Guid sellerId,
        int page = 1,
        int pageSize = 20,
        CancellationToken ct = default)
    {
        var normalizedPage = Math.Max(1, page);
        var normalizedPageSize = Math.Clamp(pageSize, 1, 50);

        var (items, totalCount) = await _repository.GetSellerLotsAsync(
            sellerId,
            normalizedPage,
            normalizedPageSize,
            ct);

        return new PagedResult<LotSummaryDto>
        {
            Items = items.Select(LotMapper.ToSummary).ToList(),
            Page = normalizedPage,
            PageSize = normalizedPageSize,
            TotalCount = totalCount,
            ServerTimeUtc = _timeProvider.GetUtcNow()
        };
    }

    private static void EnsureLotMediaEditable(Lot lot)
    {
        if (lot.Status == LotStatus.Scheduled || (lot.Status == LotStatus.Active && lot.BidsCount == 0))
        {
            return;
        }

        throw new DomainException(
            "Lot images can only be modified while the lot is scheduled or active with no bids.",
            ErrorCodes.ValidationError,
            400);
    }
}
