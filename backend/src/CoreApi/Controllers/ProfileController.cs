using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using BuildingBlocks.Contracts;
using BuildingBlocks.Domain;
using Identity.Application.Services;
using Identity.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoreApi.Controllers;

/// <summary>
/// Authenticated user profile and virtual wallet endpoints.
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1/profile")]
public sealed class ProfileController : ControllerBase
{
    private readonly ProfileService _profileService;

    public ProfileController(ProfileService profileService)
    {
        _profileService = profileService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(ProfileDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetProfile(CancellationToken ct)
        => Ok(await _profileService.GetProfileAsync(GetCurrentUserId(), ct));

    [HttpPut]
    [ProducesResponseType(typeof(ProfileDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileRequest request, CancellationToken ct)
        => Ok(await _profileService.UpdateProfileAsync(GetCurrentUserId(), request, ct));

    [HttpPost("change-password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request, CancellationToken ct)
    {
        await _profileService.ChangePasswordAsync(GetCurrentUserId(), request, ct);
        return NoContent();
    }

    [HttpPost("wallet/deposit")]
    [ProducesResponseType(typeof(WalletBalanceDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Deposit([FromBody] DepositRequest request, CancellationToken ct)
        => Ok(await _profileService.DepositAsync(GetCurrentUserId(), request, ct));

    [HttpGet("wallet/transactions")]
    [ProducesResponseType(typeof(PagedResult<WalletTransactionDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTransactions(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
        => Ok(await _profileService.GetWalletTransactionsAsync(GetCurrentUserId(), page, pageSize, ct));

    private Guid GetCurrentUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        return Guid.TryParse(raw, out var userId)
            ? userId
            : throw new DomainException("Invalid user token.", ErrorCodes.Unauthorized, 401);
    }
}
