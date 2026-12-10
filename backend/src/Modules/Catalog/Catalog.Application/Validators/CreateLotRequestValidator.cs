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
            .Must(v => v.Trim().Length is >= 3 and <= 200)
            .WithMessage("Title must be between 3 and 200 characters.");

        RuleFor(x => x.Description)
            .NotEmpty()
            .Must(v => v.Trim().Length is >= 10 and <= 5000)
            .WithMessage("Description must be between 10 and 5000 characters.");

        RuleFor(x => x.CategoryId)
            .NotEmpty();

        RuleFor(x => x.ItemCondition)
            .NotEmpty()
            .Must(LotValidationRules.IsValidItemCondition)
            .WithMessage("ItemCondition must be one of: New, LikeNew, Used, Vintage, ForParts.");

        RuleFor(x => x.Attributes)
            .Must(LotValidationRules.HasValidAttributes)
            .When(x => x.Attributes is not null)
            .WithMessage("Attributes may have at most 20 unique entries with keys (1-60 chars) and values (1-300 chars).");

        RuleFor(x => x.StartPrice)
            .GreaterThan(0m)
            .LessThanOrEqualTo(LotValidationRules.MaxMonetaryValue)
            .PrecisionScale(18, 2, ignoreTrailingZeros: true);

        RuleFor(x => x.BidStep)
            .GreaterThan(0m)
            .LessThanOrEqualTo(LotValidationRules.MaxMonetaryValue)
            .PrecisionScale(18, 2, ignoreTrailingZeros: true);

        RuleFor(x => x.ReservePrice)
            .GreaterThanOrEqualTo(x => x.StartPrice)
            .LessThanOrEqualTo(LotValidationRules.MaxMonetaryValue)
            .PrecisionScale(18, 2, ignoreTrailingZeros: true)
            .When(x => x.ReservePrice.HasValue)
            .WithMessage("ReservePrice must be greater than or equal to StartPrice.");

        RuleFor(x => x.BuyNowPrice)
            .GreaterThan(x => x.StartPrice)
            .LessThanOrEqualTo(LotValidationRules.MaxMonetaryValue)
            .PrecisionScale(18, 2, ignoreTrailingZeros: true)
            .When(x => x.BuyNowPrice.HasValue)
            .WithMessage("BuyNowPrice must be greater than StartPrice.");

        RuleFor(x => x.BuyNowPrice)
            .GreaterThanOrEqualTo(x => x.ReservePrice!.Value)
            .When(x => x.BuyNowPrice.HasValue && x.ReservePrice.HasValue)
            .WithMessage("BuyNowPrice must be greater than or equal to ReservePrice.");

        RuleFor(x => x.StartsAt)
            .Must(startsAt => startsAt!.Value >= timeProvider.GetUtcNow().AddMinutes(-5))
            .When(x => x.StartsAt.HasValue)
            .WithMessage("StartsAt cannot be in the past.");

        RuleFor(x => x.EndsAt)
            .Must((req, endsAt) =>
            {
                var now = timeProvider.GetUtcNow();
                var start = req.StartsAt ?? now;
                return endsAt >= start.AddMinutes(1)
                       && endsAt >= now.AddMinutes(1)
                       && endsAt <= now.AddDays(365);
            })
            .WithMessage("EndsAt must be between 1 minute and 365 days in the future and at least 1 minute after StartsAt.");
    }
}
