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
            if (!IsValidAttributeEntry(rawKey, rawValue, seenKeys))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsValidAttributeEntry(string? rawKey, string? rawValue, HashSet<string> seenKeys)
    {
        var key = rawKey?.Trim() ?? string.Empty;
        var value = rawValue?.Trim() ?? string.Empty;
        return key.Length is >= 1 and <= 60
               && value.Length is >= 1 and <= 300
               && seenKeys.Add(key);
    }
}
