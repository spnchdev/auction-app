using FluentValidation;

namespace BuildingBlocks.Application;

/// <summary>
/// Provides helper methods for executing FluentValidation validators uniformly.
/// </summary>
public static class ValidationExtensions
{
    public static async Task ValidateAndThrowAsync<T>(
        this IValidator<T> validator,
        T instance,
        CancellationToken ct = default)
    {
        var result = await validator.ValidateAsync(instance, ct);
        if (!result.IsValid)
        {
            throw new ValidationException(result.Errors);
        }
    }
}
