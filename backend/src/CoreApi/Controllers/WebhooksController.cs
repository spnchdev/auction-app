using Billing.Application.Services;
using Billing.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace CoreApi.Controllers;

/// <summary>
/// Payment gateway webhook callback endpoint secured by HMAC-SHA256 signature verification.
/// </summary>
[ApiController]
[Route("api/v1/webhooks")]
public sealed class WebhooksController : ControllerBase
{
    private readonly BillingService _billingService;

    public WebhooksController(BillingService billingService)
    {
        _billingService = billingService;
    }

    [HttpPost("payments")]
    [ProducesResponseType(typeof(PaymentWebhookResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> ReceivePaymentWebhook(
        [FromBody] PaymentWebhookRequest request,
        [FromHeader(Name = "X-Gateway-Signature")] string? headerSignature,
        CancellationToken ct)
    {
        var signature = !string.IsNullOrWhiteSpace(request.Signature)
            ? request.Signature
            : headerSignature ?? string.Empty;

        return Ok(await _billingService.ProcessPaymentWebhookAsync(request with { Signature = signature }, ct));
    }
}
