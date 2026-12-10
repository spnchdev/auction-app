using Catalog.Domain;

namespace Catalog.Application.Validators;

internal static class LotValidationRules
{
    internal const decimal MaxMonetaryValue = 1_000_000_000m;

    internal static bool IsValidItemCondition(string? value)
    {
        return !string.IsNullOrWhiteSpace(value)
               && !int.TryParse(value, out _)
               && Enum.TryParse<ItemCondition>(value, ignoreCase: true, out var condition)
               && Enum.IsDefined(condition);
    }

    internal static bool HasValidAttributes(Dictionary<string, string>? attributes)
    {
        if (attributes is null || attributes.Count == 0)
        {
            return true;
        }

        if (attributes.Count > 20)
        {
            return false;
        }

        var seenKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (rawKey, rawValue) in attributes)
        {
            var key = rawKey?.Trim() ?? string.Empty;
            var value = rawValue?.Trim() ?? string.Empty;
            if (key.Length is < 1 or > 60 || value.Length is < 1 or > 300)
            {
                return false;
            }

            if (!seenKeys.Add(key))
            {
                return false;
            }
        }

        return true;
    }
}
