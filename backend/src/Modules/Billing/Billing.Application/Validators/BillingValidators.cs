using Billing.Contracts;
using FluentValidation;

namespace Billing.Application.Validators;

public sealed class PayInvoiceRequestValidator : AbstractValidator<PayInvoiceRequest>
{
    private const string EmailTldPattern = @"^[^@\s]+@[^@\s]+\.[^@\s]+$";

    public PayInvoiceRequestValidator(TimeProvider timeProvider)
    {
        RuleFor(x => x.CardholderName)
            .NotEmpty()
            .Must(v => v.Trim().Length is >= 2 and <= 150)
            .WithMessage("CardholderName must be between 2 and 150 characters.");

        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress()
            .Matches(EmailTldPattern).WithMessage("Email must be a valid email address with a domain.")
            .MaximumLength(255);

        RuleFor(x => x.CardNumber)
            .NotEmpty()
            .Matches(@"^[\d\s-]+$").WithMessage("CardNumber may only contain digits, spaces, or hyphens.")
            .Must(raw =>
            {
                var digits = new string(raw.Where(char.IsDigit).ToArray());
                return digits.Length is >= 13 and <= 19 && PassesLuhn(digits);
            })
            .WithMessage("CardNumber must be a valid 13 to 19 digit card number.");

        RuleFor(x => x.Expiry)
            .NotEmpty()
            .Matches(@"^(0[1-9]|1[0-2])\/\d{2}$").WithMessage("Expiry must use MM/YY format.")
            .Must(expiry => !IsExpired(expiry, timeProvider.GetUtcNow()))
            .WithMessage("Card has expired.");

        RuleFor(x => x.Cvv)
            .NotEmpty()
            .Matches(@"^\d{3,4}$")
            .WithMessage("CVV must be 3 or 4 digits.");
    }

    private static bool PassesLuhn(string digits)
    {
        var sum = 0;
        var doubleDigit = false;
        for (var i = digits.Length - 1; i >= 0; i--)
        {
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

    private static bool IsExpired(string expiry, DateTimeOffset nowUtc)
    {
        var parts = expiry.Split('/');
        if (parts.Length != 2 ||
            !int.TryParse(parts[0], out var month) ||
            !int.TryParse(parts[1], out var yearTwoDigits) ||
            month is < 1 or > 12)
        {
            return false;
        }

        var fullYear = 2000 + yearTwoDigits;
        var cardLastDay = new DateTimeOffset(fullYear, month, DateTime.DaysInMonth(fullYear, month), 23, 59, 59, TimeSpan.Zero);
        return cardLastDay < nowUtc;
    }
}

public sealed class ShipInvoiceRequestValidator : AbstractValidator<ShipInvoiceRequest>
{
    public ShipInvoiceRequestValidator()
    {
        RuleFor(x => x.Carrier)
            .NotEmpty()
            .Must(v => v.Trim().Length is >= 2 and <= 100)
            .WithMessage("Carrier must be between 2 and 100 characters.");

        RuleFor(x => x.TrackingNumber)
            .NotEmpty()
            .Must(v => v.Trim().Length is >= 3 and <= 100)
            .WithMessage("TrackingNumber must be between 3 and 100 characters.")
            .Matches(@"^[A-Za-z0-9\-\s_]+$")
            .WithMessage("TrackingNumber may only contain letters, digits, hyphens, underscores, and spaces.");
    }
}

public sealed class PaymentWebhookRequestValidator : AbstractValidator<PaymentWebhookRequest>
{
    private static readonly HashSet<string> AllowedStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "succeeded",
        "paid",
        "failed",
        "declined",
        "cancelled"
    };

    public PaymentWebhookRequestValidator()
    {
        RuleFor(x => x.InvoiceId).NotEmpty();
        RuleFor(x => x.ExternalTransactionId).NotEmpty().MaximumLength(128);
        RuleFor(x => x.Status)
            .NotEmpty()
            .MaximumLength(50)
            .Must(status => AllowedStatuses.Contains(status.Trim()))
            .WithMessage("Webhook status must be one of: Succeeded, Paid, Failed, Declined, Cancelled.");
        RuleFor(x => x.Signature).NotEmpty().MaximumLength(256);
    }
}
