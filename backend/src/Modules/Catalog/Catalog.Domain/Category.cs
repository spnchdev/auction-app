using BuildingBlocks.Domain;

namespace Catalog.Domain;

/// <summary>
/// Bilingual product category for auction lots.
/// </summary>
public sealed class Category : Entity
{
    public string Slug { get; private set; } = string.Empty;
    public string NameEn { get; private set; } = string.Empty;
    public string NameUk { get; private set; } = string.Empty;

    private Category()
    {
    }

    public static Category Create(Guid id, string slug, string nameEn, string nameUk)
    {
        return new Category
        {
            Id = id,
            Slug = slug.Trim().ToLowerInvariant(),
            NameEn = nameEn.Trim(),
            NameUk = nameUk.Trim()
        };
    }
}
