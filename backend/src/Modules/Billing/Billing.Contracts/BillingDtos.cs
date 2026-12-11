namespace Billing.Contracts;

public sealed record InvoiceSummaryDto(
    Guid Id,
    string InvoiceNumber,
    Guid LotId,
    string LotTitle,
    Guid BuyerId,
    Guid SellerId,
    string Role,
    decimal FinalBidAmount,
    decimal PlatformFee,
    decimal TotalAmount,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? PaidAt,
    DateTimeOffset? CompletedAt);

public sealed record ShipmentDto(
    Guid Id,
    string Carrier,
    string TrackingNumber,
    string ShippingInstructions,
    DateTimeOffset ShippedAt,
    DateTimeOffset? DeliveredAt);

public sealed record PaymentTransactionDto(
    Guid Id,
    string GatewayToken,
    string? ExternalTransactionId,
    decimal Amount,
    string Status,
    string? FailureReason,
    DateTimeOffset CreatedAt);

public sealed record InvoiceDetailDto(
    Guid Id,
    string InvoiceNumber,
    Guid LotId,
    string LotTitle,
    Guid BuyerId,
    Guid SellerId,
    string Role,
    decimal FinalBidAmount,
    decimal PlatformFee,
    decimal TotalAmount,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? PaidAt,
    DateTimeOffset? CompletedAt,
    string ShippingInstructions,
    ShipmentDto? Shipment,
    IReadOnlyList<PaymentTransactionDto> Transactions);

public sealed record PayInvoiceRequest(
    string CardholderName,
    string Email,
    string CardNumber,
    string Expiry,
    string Cvv);

public sealed record PayInvoiceResponse(
    Guid InvoiceId,
    string Status,
    string ExternalTransactionId);

public sealed record PaymentWebhookRequest(
    Guid InvoiceId,
    string ExternalTransactionId,
    string Status,
    string Signature);

public sealed record PaymentWebhookResponse(bool Acknowledged);

public sealed record ShipInvoiceRequest(
    string Carrier,
    string TrackingNumber);
