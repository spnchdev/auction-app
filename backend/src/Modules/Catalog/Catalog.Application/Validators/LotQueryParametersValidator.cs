using Catalog.Contracts;
using Catalog.Domain;
using FluentValidation;

namespace Catalog.Application.Validators;

/// <summary>
/// Validates catalog search, filtering, sorting, and pagination query parameters.
/// </summary>
public sealed class LotQueryParametersValidator : AbstractValidator<LotQueryParameters>
{
    private static readonly HashSet<string> AllowedSortBy = new(StringComparer.OrdinalIgnoreCase)
    {
        "popularity",
        "priceAsc",
        "priceDesc",
        "endingSoon",
        "newest"
    };

    public LotQueryParametersValidator()
    {
        RuleFor(x => x.Search)
            .MaximumLength(200)
            .When(x => x.Search is not null);

        RuleFor(x => x.CategoryId)
            .NotEqual(Guid.Empty)
            .When(x => x.CategoryId.HasValue);

        RuleFor(x => x.MinPrice)
            .InclusiveBetween(0m, 1_000_000_000m)
            .When(x => x.MinPrice.HasValue);

        RuleFor(x => x.MaxPrice)
            .InclusiveBetween(0m, 1_000_000_000m)
            .When(x => x.MaxPrice.HasValue);

        RuleFor(x => x.MaxPrice)
            .GreaterThanOrEqualTo(x => x.MinPrice!.Value)
            .When(x => x.MinPrice.HasValue && x.MaxPrice.HasValue)
            .WithMessage("MaxPrice must be greater than or equal to MinPrice.");

        RuleFor(x => x.Status)
            .Must(AreValidStatuses)
            .When(x => !string.IsNullOrWhiteSpace(x.Status))
            .WithMessage("Status contains an unrecognized lot status.");

        RuleFor(x => x.SortBy)
            .Must(sort => AllowedSortBy.Contains(sort!.Trim()))
            .When(x => !string.IsNullOrWhiteSpace(x.SortBy))
            .WithMessage("SortBy must be one of: popularity, priceAsc, priceDesc, endingSoon, newest.");

        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1);

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 50);
    }

    private static bool AreValidStatuses(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return true;
        }

        var tokens = raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var token in tokens)
        {
            if (int.TryParse(token, out _) ||
                !Enum.TryParse<LotStatus>(token, ignoreCase: true, out var status) ||
                !Enum.IsDefined(status))
            {
                return false;
            }
        }

        return true;
    }
}
