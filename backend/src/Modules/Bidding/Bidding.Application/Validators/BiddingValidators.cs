using Bidding.Contracts;
using FluentValidation;

namespace Bidding.Application.Validators;

public sealed class PlaceBidRequestValidator : AbstractValidator<PlaceBidRequest>
{
    public PlaceBidRequestValidator()
    {
        RuleFor(x => x.Amount)
            .GreaterThan(0m)
            .LessThanOrEqualTo(1_000_000_000m)
            .PrecisionScale(18, 2, ignoreTrailingZeros: true)
            .WithMessage("Amount must be greater than 0 and have at most 2 decimal places.");
    }
}

public sealed class PlaceProxyBidRequestValidator : AbstractValidator<PlaceProxyBidRequest>
{
    public PlaceProxyBidRequestValidator()
    {
        RuleFor(x => x.MaxAmount)
            .GreaterThan(0m)
            .LessThanOrEqualTo(1_000_000_000m)
            .PrecisionScale(18, 2, ignoreTrailingZeros: true)
            .WithMessage("MaxAmount must be greater than 0 and have at most 2 decimal places.");
    }
}
