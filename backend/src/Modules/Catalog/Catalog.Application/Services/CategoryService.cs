using Catalog.Application.Abstractions;
using Catalog.Contracts;

namespace Catalog.Application.Services;

/// <summary>
/// Read service for bilingual product categories.
/// </summary>
public sealed class CategoryService
{
    private readonly ICatalogRepository _repository;

    public CategoryService(ICatalogRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyList<CategoryDto>> GetAllAsync(CancellationToken ct = default)
    {
        var categories = await _repository.GetCategoriesAsync(ct);
        return categories
            .Select(c => new CategoryDto(c.Id, c.Slug, c.NameEn, c.NameUk))
            .ToList();
    }
}
