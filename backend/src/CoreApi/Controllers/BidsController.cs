using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Bidding.Application.Services;
using Bidding.Contracts;
using BuildingBlocks.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoreApi.Controllers;

/// <summary>
/// Manual bidding, Proxy Bidding, Buy-Now, and bid history endpoints.
/// </summary>
[ApiController]
[Route("api/v1/lots/{id:guid}")]
public sealed class BidsController : ControllerBase
{
    private readonly BiddingService _biddingService;

    public BidsController(BiddingService biddingService)
    {
        _biddingService = biddingService;
    }

    [Authorize]
    [HttpPost("bids")]
    [ProducesResponseType(typeof(PlaceBidResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> PlaceBid(Guid id, [FromBody] PlaceBidRequest request, CancellationToken ct)
        => Ok(await _biddingService.PlaceManualBidAsync(id, GetCurrentUserId(), request, ct));

    [Authorize]
    [HttpPost("proxy-bids")]
    [ProducesResponseType(typeof(PlaceProxyBidResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> PlaceProxyBid(
        Guid id,
        [FromBody] PlaceProxyBidRequest request,
        CancellationToken ct)
        => Ok(await _biddingService.PlaceProxyBidAsync(id, GetCurrentUserId(), request, ct));

    [Authorize]
    [HttpPost("buy-now")]
    [ProducesResponseType(typeof(BuyNowResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> BuyNow(Guid id, CancellationToken ct)
        => Ok(await _biddingService.BuyNowAsync(id, GetCurrentUserId(), ct));

    [HttpGet("bids")]
    [ProducesResponseType(typeof(IReadOnlyList<BidHistoryItemDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetHistory(
        Guid id,
        [FromQuery] int limit = 20,
        CancellationToken ct = default)
        => Ok(await _biddingService.GetBidHistoryAsync(id, limit, ct));

    [Authorize]
    [HttpGet("/api/v1/profile/active-bids")]
    [ProducesResponseType(typeof(IReadOnlyList<ActiveBidSummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetActiveBids(CancellationToken ct)
        => Ok(await _biddingService.GetActiveBidsForUserAsync(GetCurrentUserId(), ct));

    private Guid GetCurrentUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        return Guid.TryParse(raw, out var userId)
            ? userId
            : throw new DomainException("Invalid user token.", ErrorCodes.Unauthorized, 401);
    }
}
