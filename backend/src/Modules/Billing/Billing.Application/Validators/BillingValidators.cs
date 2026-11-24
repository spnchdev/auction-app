using Billing.Contracts;
using FluentValidation;

namespace Billing.Application.Validators;

public sealed class PayInvoiceRequestValidator : AbstractValidator<PayInvoiceRequest>
{
    public PayInvoiceRequestValidator()
    {
        RuleFor(x => x.CardholderName)
            .NotEmpty()
            .MaximumLength(150);

        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress();

        RuleFor(x => x.CardNumber)
            .NotEmpty()
            .Must(raw =>
            {
                var digits = new string(raw.Where(char.IsDigit).ToArray());
                return digits.Length is >= 13 and <= 19;
            })
            .WithMessage("CardNumber must contain 13 to 19 digits.");

        RuleFor(x => x.Expiry)
            .NotEmpty()
            .Matches(@"^(0[1-9]|1[0-2])\/\d{2}$")
            .WithMessage("Expiry must use MM/YY format.");

        RuleFor(x => x.Cvv)
            .NotEmpty()
            .Matches(@"^\d{3,4}$")
            .WithMessage("CVV must be 3 or 4 digits.");
    }
}

public sealed class ShipInvoiceRequestValidator : AbstractValidator<ShipInvoiceRequest>
{
    public ShipInvoiceRequestValidator()
    {
        RuleFor(x => x.Carrier)
            .NotEmpty()
            .MinimumLength(2)
            .MaximumLength(100);

        RuleFor(x => x.TrackingNumber)
            .NotEmpty()
            .MinimumLength(3)
            .MaximumLength(100);
    }
}
