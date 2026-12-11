using Billing.Application.Abstractions;
using Billing.Contracts;
using Billing.Domain;
using BuildingBlocks.Contracts.Events;
using BuildingBlocks.Domain;
using Catalog.Contracts;
using FluentValidation;
using Identity.Contracts;

namespace Billing.Application.Services;

/// <summary>
/// Manages invoice generation, tokenized checkout, HMAC webhook settlement, shipping, and escrow payout.
/// </summary>
public sealed class BillingService : IBillingInvoiceContract
{
    private readonly IBillingRepository _repository;
    private readonly IPaymentGatewayClient _gateway;
    private readonly ICatalogLotContract _catalog;
    private readonly IWalletHoldService _walletHold;
    private readonly IEventBus _eventBus;
    private readonly IValidator<PayInvoiceRequest> _payValidator;
    private readonly IValidator<ShipInvoiceRequest> _shipValidator;
    private readonly IValidator<PaymentWebhookRequest> _webhookValidator;
    private readonly TimeProvider _timeProvider;

    public BillingService(
        IBillingRepository repository,
        IPaymentGatewayClient gateway,
        ICatalogLotContract catalog,
        IWalletHoldService walletHold,
        IEventBus eventBus,
        IValidator<PayInvoiceRequest> payValidator,
        IValidator<ShipInvoiceRequest> shipValidator,
        IValidator<PaymentWebhookRequest> webhookValidator,
        TimeProvider timeProvider)
    {
        _repository = repository;
        _gateway = gateway;
        _catalog = catalog;
        _walletHold = walletHold;
        _eventBus = eventBus;
        _payValidator = payValidator;
        _shipValidator = shipValidator;
        _webhookValidator = webhookValidator;
        _timeProvider = timeProvider;
    }

    public async Task<CreatedInvoiceDto> CreateInvoiceForSoldLotAsync(
        Guid lotId,
        string lotTitle,
        Guid buyerId,
        Guid sellerId,
        decimal finalBidAmount,
        CancellationToken ct = default)
    {
        var existing = await _repository.GetInvoiceByLotIdAsync(lotId, ct);
        if (existing is not null)
        {
            return new CreatedInvoiceDto(existing.Id, existing.InvoiceNumber, existing.TotalAmount);
        }

        var now = _timeProvider.GetUtcNow();
        var invoiceNumber = $"INV-{now.UtcDateTime:yyyy}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
        var invoice = Invoice.Create(lotId, buyerId, sellerId, finalBidAmount, invoiceNumber, now);

        await _repository.AddInvoiceAsync(invoice, ct);
        await _repository.SaveChangesAsync(ct);

        await _eventBus.PublishAsync("invoice.created", new InvoiceCreatedEvent
        {
            InvoiceId = invoice.Id,
            InvoiceNumber = invoice.InvoiceNumber,
            LotId = invoice.LotId,
            LotTitle = lotTitle,
            BuyerId = invoice.BuyerId,
            TotalAmount = invoice.TotalAmount,
            OccurredAtUtc = now
        }, ct);

        return new CreatedInvoiceDto(invoice.Id, invoice.InvoiceNumber, invoice.TotalAmount);
    }

    public async Task<IReadOnlyList<InvoiceSummaryDto>> GetInvoicesForUserAsync(
        Guid userId,
        CancellationToken ct = default)
    {
        var invoices = await _repository.GetInvoicesForUserAsync(userId, ct);
        if (invoices.Count == 0)
        {
            return [];
        }

        var lotIds = invoices.Select(i => i.LotId).Distinct().ToList();
        var snapshots = await _catalog.GetLotSnapshotsAsync(lotIds, ct);

        return invoices.Select(i =>
        {
            var title = snapshots.TryGetValue(i.LotId, out var snap) ? snap.Title : "Auction Lot";
            var role = i.BuyerId == userId ? "Buyer" : "Seller";
            return new InvoiceSummaryDto(
                i.Id,
                i.InvoiceNumber,
                i.LotId,
                title,
                i.BuyerId,
                i.SellerId,
                role,
                i.FinalBidAmount,
                i.PlatformFee,
                i.TotalAmount,
                i.Status.ToString(),
                i.CreatedAt,
                i.PaidAt,
                i.CompletedAt);
        }).ToList();
    }

    public async Task<InvoiceDetailDto> GetInvoiceByIdAsync(
        Guid invoiceId,
        Guid userId,
        CancellationToken ct = default)
    {
        var invoice = await _repository.GetInvoiceByIdAsync(invoiceId, ct)
            ?? throw new DomainException("Invoice not found.", ErrorCodes.NotFound, 404);

        if (invoice.BuyerId != userId && invoice.SellerId != userId)
        {
            throw new DomainException("You do not have access to this invoice.", ErrorCodes.Forbidden, 403);
        }

        var lot = await _catalog.GetLotSnapshotAsync(invoice.LotId, ct);
        return ToDetailDto(invoice, userId, lot?.Title ?? "Auction Lot");
    }

    public async Task<PayInvoiceResponse> PayInvoiceAsync(
        Guid invoiceId,
        Guid buyerId,
        PayInvoiceRequest request,
        CancellationToken ct = default)
    {
        await _payValidator.ValidateAndThrowAsync(request, ct);

        var invoice = await _repository.GetInvoiceByIdAsync(invoiceId, ct)
            ?? throw new DomainException("Invoice not found.", ErrorCodes.NotFound, 404);

        if (invoice.BuyerId != buyerId)
        {
            throw new DomainException("Only the winning buyer can pay this invoice.", ErrorCodes.Forbidden, 403);
        }

        if (invoice.Status != InvoiceStatus.Unpaid)
        {
            throw new DomainException("Invoice has already been paid or cancelled.", ErrorCodes.ValidationError);
        }

        var charge = await _gateway.ChargeAsync(invoiceId, invoice.TotalAmount, request, ct);
        var now = _timeProvider.GetUtcNow();

        var tx = PaymentTransaction.CreatePending(
            invoice.Id,
            charge.GatewayToken,
            charge.ExternalTransactionId,
            invoice.TotalAmount,
            now);

        if (!charge.Succeeded)
        {
            tx.MarkFailed(charge.FailureReason ?? "Payment declined.");
            await _repository.AddPaymentTransactionAsync(tx, ct);
            await _repository.SaveChangesAsync(ct);

            throw new DomainException(
                charge.FailureReason ?? "Payment failed.",
                ErrorCodes.ValidationError);
        }

        await _repository.AddPaymentTransactionAsync(tx, ct);
        await _repository.SaveChangesAsync(ct);

        await ProcessPaymentWebhookAsync(new PaymentWebhookRequest(
            invoice.Id,
            charge.ExternalTransactionId,
            "Succeeded",
            charge.WebhookSignature), ct);

        return new PayInvoiceResponse(invoice.Id, InvoiceStatus.PaidInEscrow.ToString(), charge.ExternalTransactionId);
    }

    public async Task<PaymentWebhookResponse> ProcessPaymentWebhookAsync(
        PaymentWebhookRequest request,
        CancellationToken ct = default)
    {
        if (!_gateway.VerifyWebhookSignature(request.InvoiceId, request.ExternalTransactionId, request.Status, request.Signature))
        {
            throw new DomainException("Invalid payment webhook signature.", ErrorCodes.Unauthorized, 401);
        }

        await _webhookValidator.ValidateAndThrowAsync(request, ct);

        var invoice = await _repository.GetInvoiceByIdAsync(request.InvoiceId, ct)
            ?? throw new DomainException("Invoice not found.", ErrorCodes.NotFound, 404);

        if (invoice.Status is InvoiceStatus.PaidInEscrow or InvoiceStatus.Shipped or InvoiceStatus.Completed)
        {
            return new PaymentWebhookResponse(true);
        }

        var tx = invoice.Transactions
            .OrderByDescending(t => t.CreatedAt)
            .FirstOrDefault(t => t.ExternalTransactionId == request.ExternalTransactionId);

        if (string.Equals(request.Status, "Succeeded", StringComparison.OrdinalIgnoreCase))
        {
            tx?.MarkSucceeded(request.ExternalTransactionId);
            invoice.MarkPaidInEscrow(_timeProvider.GetUtcNow());
            if (!await _repository.TrySaveChangesAsync(ct))
            {
                return new PaymentWebhookResponse(true);
            }

            await _walletHold.DebitHeldFundsAsync(invoice.BuyerId, invoice.FinalBidAmount, invoice.LotId, ct);
        }
        else
        {
            tx?.MarkFailed($"Gateway status: {request.Status}");
            await _repository.SaveChangesAsync(ct);
        }

        return new PaymentWebhookResponse(true);
    }

    public async Task<InvoiceDetailDto> ShipInvoiceAsync(
        Guid invoiceId,
        Guid sellerId,
        ShipInvoiceRequest request,
        CancellationToken ct = default)
    {
        await _shipValidator.ValidateAndThrowAsync(request, ct);

        var invoice = await _repository.GetInvoiceByIdAsync(invoiceId, ct)
            ?? throw new DomainException("Invoice not found.", ErrorCodes.NotFound, 404);

        if (invoice.SellerId != sellerId)
        {
            throw new DomainException("Only the lot seller can dispatch shipment.", ErrorCodes.Forbidden, 403);
        }

        var now = _timeProvider.GetUtcNow();
        var instructions = BuildShippingInstructions(invoice.InvoiceNumber);
        var shipment = Shipment.Create(invoice.Id, request.Carrier, request.TrackingNumber, instructions, now);

        invoice.MarkShipped(shipment);
        await _repository.AddShipmentAsync(shipment, ct);
        await _repository.SaveChangesAsync(ct);

        var lot = await _catalog.GetLotSnapshotAsync(invoice.LotId, ct);
        return ToDetailDto(invoice, sellerId, lot?.Title ?? "Auction Lot");
    }

    public async Task<InvoiceDetailDto> ConfirmDeliveryAsync(
        Guid invoiceId,
        Guid buyerId,
        CancellationToken ct = default)
    {
        var invoice = await _repository.GetInvoiceByIdAsync(invoiceId, ct)
            ?? throw new DomainException("Invoice not found.", ErrorCodes.NotFound, 404);

        if (invoice.BuyerId != buyerId)
        {
            throw new DomainException("Only the winning buyer can confirm delivery.", ErrorCodes.Forbidden, 403);
        }

        invoice.MarkCompleted(_timeProvider.GetUtcNow());
        await _repository.SaveChangesAsync(ct);

        await _walletHold.CreditEscrowPayoutAsync(invoice.SellerId, invoice.FinalBidAmount, invoice.LotId, ct);

        var lot = await _catalog.GetLotSnapshotAsync(invoice.LotId, ct);
        return ToDetailDto(invoice, buyerId, lot?.Title ?? "Auction Lot");
    }

    private static string BuildShippingInstructions(string invoiceNumber)
        => $"Pack item securely with insured tracking for invoice {invoiceNumber} and dispatch within 3 business days.";

    private static InvoiceDetailDto ToDetailDto(Invoice invoice, Guid viewerUserId, string lotTitle)
    {
        var role = invoice.BuyerId == viewerUserId ? "Buyer" : "Seller";
        var shipmentDto = invoice.Shipment is null
            ? null
            : new ShipmentDto(
                invoice.Shipment.Id,
                invoice.Shipment.Carrier,
                invoice.Shipment.TrackingNumber,
                invoice.Shipment.ShippingInstructions,
                invoice.Shipment.ShippedAt,
                invoice.Shipment.DeliveredAt);

        var txDtos = invoice.Transactions
            .OrderByDescending(t => t.CreatedAt)
            .Select(t => new PaymentTransactionDto(
                t.Id,
                t.GatewayToken,
                t.ExternalTransactionId,
                t.Amount,
                t.Status.ToString(),
                t.FailureReason,
                t.CreatedAt))
            .ToList();

        return new InvoiceDetailDto(
            invoice.Id,
            invoice.InvoiceNumber,
            invoice.LotId,
            lotTitle,
            invoice.BuyerId,
            invoice.SellerId,
            role,
            invoice.FinalBidAmount,
            invoice.PlatformFee,
            invoice.TotalAmount,
            invoice.Status.ToString(),
            invoice.CreatedAt,
            invoice.PaidAt,
            invoice.CompletedAt,
            BuildShippingInstructions(invoice.InvoiceNumber),
            shipmentDto,
            txDtos);
    }
}
