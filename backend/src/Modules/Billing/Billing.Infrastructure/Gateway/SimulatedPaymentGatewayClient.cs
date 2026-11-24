using System.Security.Cryptography;
using System.Text;
using Billing.Application.Abstractions;
using Billing.Contracts;
using Microsoft.Extensions.Configuration;

namespace Billing.Infrastructure.Gateway;

/// <summary>
/// Simulated PCI-isolated payment gateway adapter performing Luhn/expiry checks, tokenization, and HMAC-SHA256 signing.
/// </summary>
public sealed class SimulatedPaymentGatewayClient : IPaymentGatewayClient
{
    private const string DefaultWebhookSecret = "DEV_SIMULATED_GATEWAY_WEBHOOK_SECRET_2026";
    private readonly byte[] _webhookSecretBytes;
    private readonly TimeProvider _timeProvider;

    public SimulatedPaymentGatewayClient(IConfiguration configuration, TimeProvider timeProvider)
    {
        var secret = configuration["PaymentGateway:WebhookSecret"];
        _webhookSecretBytes = Encoding.UTF8.GetBytes(
            string.IsNullOrWhiteSpace(secret) ? DefaultWebhookSecret : secret);
        _timeProvider = timeProvider;
    }

    public Task<GatewayChargeResult> ChargeAsync(
        Guid invoiceId,
        decimal amount,
        PayInvoiceRequest cardInput,
        CancellationToken ct = default)
    {
        var digits = new string(cardInput.CardNumber.Where(char.IsDigit).ToArray());
        var token = $"tok_sim_{Guid.NewGuid():N}";
        var externalTxId = $"tx_sim_{Guid.NewGuid():N}";

        if (!PassesLuhn(digits))
        {
            return Task.FromResult(new GatewayChargeResult(
                token,
                externalTxId,
                false,
                "Card number failed Luhn validation.",
                string.Empty));
        }

        if (!IsExpiryValid(cardInput.Expiry, _timeProvider.GetUtcNow()))
        {
            return Task.FromResult(new GatewayChargeResult(
                token,
                externalTxId,
                false,
                "Card is expired.",
                string.Empty));
        }

        if (digits.EndsWith("0002", StringComparison.Ordinal))
        {
            return Task.FromResult(new GatewayChargeResult(
                token,
                externalTxId,
                false,
                "Simulated card decline.",
                string.Empty));
        }

        var signature = ComputeWebhookSignature(invoiceId, externalTxId, "Succeeded");
        return Task.FromResult(new GatewayChargeResult(
            token,
            externalTxId,
            true,
            null,
            signature));
    }

    public bool VerifyWebhookSignature(
        Guid invoiceId,
        string externalTransactionId,
        string status,
        string signature)
    {
        if (string.IsNullOrWhiteSpace(signature))
        {
            return false;
        }

        var expected = ComputeWebhookSignature(invoiceId, externalTransactionId, status);
        var expectedBytes = Encoding.UTF8.GetBytes(expected);
        var providedBytes = Encoding.UTF8.GetBytes(signature.Trim().ToLowerInvariant());

        return expectedBytes.Length == providedBytes.Length &&
               CryptographicOperations.FixedTimeEquals(expectedBytes, providedBytes);
    }

    public string ComputeWebhookSignature(Guid invoiceId, string externalTransactionId, string status)
    {
        var payload = $"{invoiceId:D}:{externalTransactionId}:{status}";
        var hash = HMACSHA256.HashData(_webhookSecretBytes, Encoding.UTF8.GetBytes(payload));
        return Convert.ToHexStringLower(hash);
    }

    public static bool PassesLuhn(string digits)
    {
        if (digits.Length is < 13 or > 19)
        {
            return false;
        }

        var sum = 0;
        var doubleDigit = false;

        for (var i = digits.Length - 1; i >= 0; i--)
        {
            if (digits[i] is < '0' or > '9')
            {
                return false;
            }

            var value = digits[i] - '0';
            if (doubleDigit)
            {
                value *= 2;
                if (value > 9)
                {
                    value -= 9;
                }
            }

            sum += value;
            doubleDigit = !doubleDigit;
        }

        return sum % 10 == 0;
    }

    private static bool IsExpiryValid(string expiry, DateTimeOffset now)
    {
        var parts = expiry.Split('/');
        if (parts.Length != 2 ||
            !int.TryParse(parts[0], out var month) ||
            !int.TryParse(parts[1], out var twoDigitYear) ||
            month is < 1 or > 12)
        {
            return false;
        }

        var year = 2000 + twoDigitYear;
        var expiryEnd = new DateTimeOffset(year, month, DateTime.DaysInMonth(year, month), 23, 59, 59, TimeSpan.Zero);
        return expiryEnd >= now;
    }
}
