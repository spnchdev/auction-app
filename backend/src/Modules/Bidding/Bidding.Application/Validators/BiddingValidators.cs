using Bidding.Contracts;
using FluentValidation;

namespace Bidding.Application.Validators;

public sealed class PlaceBidRequestValidator : AbstractValidator<PlaceBidRequest>
{
    public PlaceBidRequestValidator()
    {
        RuleFor(x => x.Amount).GreaterThan(0);
    }
}

public sealed class PlaceProxyBidRequestValidator : AbstractValidator<PlaceProxyBidRequest>
{
    public PlaceProxyBidRequestValidator()
    {
        RuleFor(x => x.MaxAmount).GreaterThan(0);
    }
}
