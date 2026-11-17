using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using BuildingBlocks.Contracts;
using BuildingBlocks.Domain;
using Catalog.Application.Services;
using Catalog.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoreApi.Controllers;

/// <summary>
/// Auction lot browsing, Hot Lots, creation, and media upload endpoints.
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
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
        => Ok(await _lotService.GetLotByIdAsync(id, ct));

    [Authorize]
    [HttpPost]
    [ProducesResponseType(typeof(LotDetailDto), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create([FromBody] CreateLotRequest request, CancellationToken ct)
    {
        var created = await _lotService.CreateLotAsync(GetCurrentUserId(), request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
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

            var result = await _lotService.UploadImagesAsync(id, GetCurrentUserId(), uploaded, ct);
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
    [HttpGet("/api/v1/profile/lots")]
    [ProducesResponseType(typeof(PagedResult<LotSummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSellerLots(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
        => Ok(await _lotService.GetSellerLotsAsync(GetCurrentUserId(), page, pageSize, ct));

    private Guid GetCurrentUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        return Guid.TryParse(raw, out var userId)
            ? userId
            : throw new DomainException("Invalid user token.", ErrorCodes.Unauthorized, 401);
    }
}
