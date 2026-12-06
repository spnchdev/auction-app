using Catalog.Contracts;
using Catalog.Domain;
using FluentValidation;

namespace Catalog.Application.Validators;

/// <summary>
/// Validates lot creation requests against domain pricing, condition, and schedule rules.
/// </summary>
public sealed class CreateLotRequestValidator : AbstractValidator<CreateLotRequest>
{
    public CreateLotRequestValidator(TimeProvider timeProvider)
    {
        RuleFor(x => x.Title)
            .NotEmpty()
            .MinimumLength(3)
            .MaximumLength(200);

        RuleFor(x => x.Description)
            .NotEmpty()
            .MinimumLength(10)
            .MaximumLength(5000);

        RuleFor(x => x.CategoryId)
            .NotEmpty();

        RuleFor(x => x.ItemCondition)
            .NotEmpty()
            .Must(value => Enum.TryParse<ItemCondition>(value, ignoreCase: true, out _))
            .WithMessage("ItemCondition must be one of: New, LikeNew, Used, Vintage, ForParts.");

        RuleFor(x => x.StartPrice)
            .GreaterThan(0);

        RuleFor(x => x.BidStep)
            .GreaterThan(0);

        RuleFor(x => x.ReservePrice)
            .GreaterThanOrEqualTo(x => x.StartPrice)
            .When(x => x.ReservePrice.HasValue)
            .WithMessage("ReservePrice must be greater than or equal to StartPrice.");

        RuleFor(x => x.BuyNowPrice)
            .GreaterThan(x => x.StartPrice)
            .When(x => x.BuyNowPrice.HasValue)
            .WithMessage("BuyNowPrice must be greater than StartPrice.");

        RuleFor(x => x.BuyNowPrice)
            .GreaterThanOrEqualTo(x => x.ReservePrice!.Value)
            .When(x => x.BuyNowPrice.HasValue && x.ReservePrice.HasValue)
            .WithMessage("BuyNowPrice must be greater than or equal to ReservePrice.");

        RuleFor(x => x.EndsAt)
            .Must((req, endsAt) =>
            {
                var now = timeProvider.GetUtcNow();
                var start = req.StartsAt ?? now;
                return endsAt >= start.AddMinutes(1) && endsAt >= now.AddMinutes(1);
            })
            .WithMessage("EndsAt must be in the future and at least 1 minute after StartsAt.");
    }
}
