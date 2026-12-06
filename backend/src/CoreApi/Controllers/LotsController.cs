using BuildingBlocks.Contracts;
using Catalog.Application.Services;
using Catalog.Contracts;
using CoreApi.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoreApi.Controllers;

/// <summary>
/// Auction lot browsing, Hot Lots, creation, updates, cancellation, and media management endpoints.
/// </summary>
[ApiController]
[Route("api/v1/lots")]
public sealed class LotsController : ControllerBase
{
    private readonly LotService _lotService;

    public LotsController(LotService lotService)
    {
        _lotService = lotService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<LotSummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Query(
        [FromQuery] LotQueryParameters query,
        CancellationToken ct)
        => Ok(await _lotService.QueryLotsAsync(query, ct));

    [HttpGet("hot")]
    [ProducesResponseType(typeof(HotLotsResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetHot([FromQuery] int limit = 4, CancellationToken ct = default)
        => Ok(await _lotService.GetHotLotsAsync(limit, ct));

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(LotDetailDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetById(
        Guid id,
        [FromQuery] bool trackView = true,
        CancellationToken ct = default)
        => Ok(await _lotService.GetLotByIdAsync(id, trackView, ct));

    [Authorize]
    [HttpPost]
    [ProducesResponseType(typeof(LotDetailDto), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create([FromBody] CreateLotRequest request, CancellationToken ct)
    {
        var created = await _lotService.CreateLotAsync(User.GetRequiredUserId(), request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [Authorize]
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(LotDetailDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateLotRequest request,
        CancellationToken ct)
        => Ok(await _lotService.UpdateLotAsync(id, User.GetRequiredUserId(), request, ct));

    [Authorize]
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
    {
        await _lotService.CancelLotAsync(id, User.GetRequiredUserId(), ct);
        return NoContent();
    }

    [Authorize]
    [HttpPost("{id:guid}/images")]
    [RequestSizeLimit(26_214_400)]
    [ProducesResponseType(typeof(IReadOnlyList<LotImageDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> UploadImages(
        Guid id,
        [FromForm] List<IFormFile> files,
        CancellationToken ct)
    {
        var uploaded = new List<UploadedImageFile>(files.Count);
        try
        {
            foreach (var file in files)
            {
                var stream = file.OpenReadStream();
                uploaded.Add(new UploadedImageFile(file.FileName, file.ContentType, file.Length, stream));
            }

            var result = await _lotService.UploadImagesAsync(id, User.GetRequiredUserId(), uploaded, ct);
            return StatusCode(StatusCodes.Status201Created, result);
        }
        finally
        {
            foreach (var item in uploaded)
            {
                await item.Content.DisposeAsync();
            }
        }
    }

    [Authorize]
    [HttpDelete("{id:guid}/images/{imageId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteImage(Guid id, Guid imageId, CancellationToken ct)
    {
        await _lotService.DeleteImageAsync(id, imageId, User.GetRequiredUserId(), ct);
        return NoContent();
    }

    [Authorize]
    [HttpGet("/api/v1/profile/lots")]
    [ProducesResponseType(typeof(PagedResult<LotSummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSellerLots(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
        => Ok(await _lotService.GetSellerLotsAsync(User.GetRequiredUserId(), page, pageSize, ct));
}
