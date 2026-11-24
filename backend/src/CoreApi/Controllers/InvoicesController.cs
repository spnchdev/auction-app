using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Billing.Application.Services;
using Billing.Contracts;
using BuildingBlocks.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoreApi.Controllers;

/// <summary>
/// Settlement invoice, checkout payment, shipping, and escrow confirmation endpoints.
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1/invoices")]
public sealed class InvoicesController : ControllerBase
{
    private readonly BillingService _billingService;

    public InvoicesController(BillingService billingService)
    {
        _billingService = billingService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<InvoiceSummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await _billingService.GetInvoicesForUserAsync(GetCurrentUserId(), ct));

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(InvoiceDetailDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
        => Ok(await _billingService.GetInvoiceByIdAsync(id, GetCurrentUserId(), ct));

    [HttpPost("{id:guid}/pay")]
    [ProducesResponseType(typeof(PayInvoiceResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Pay(Guid id, [FromBody] PayInvoiceRequest request, CancellationToken ct)
        => Ok(await _billingService.PayInvoiceAsync(id, GetCurrentUserId(), request, ct));

    [HttpPost("{id:guid}/ship")]
    [ProducesResponseType(typeof(InvoiceDetailDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Ship(Guid id, [FromBody] ShipInvoiceRequest request, CancellationToken ct)
        => Ok(await _billingService.ShipInvoiceAsync(id, GetCurrentUserId(), request, ct));

    [HttpPost("{id:guid}/confirm-delivery")]
    [ProducesResponseType(typeof(InvoiceDetailDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> ConfirmDelivery(Guid id, CancellationToken ct)
        => Ok(await _billingService.ConfirmDeliveryAsync(id, GetCurrentUserId(), ct));

    private Guid GetCurrentUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        return Guid.TryParse(raw, out var userId)
            ? userId
            : throw new DomainException("Invalid user token.", ErrorCodes.Unauthorized, 401);
    }
}
