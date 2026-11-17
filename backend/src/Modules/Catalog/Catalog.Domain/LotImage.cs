using BuildingBlocks.Domain;

namespace Catalog.Domain;

/// <summary>
/// Uploaded media attachment belonging to a lot.
/// </summary>
public sealed class LotImage : Entity
{
    public Guid LotId { get; private set; }
    public string FileName { get; private set; } = string.Empty;
    public string Url { get; private set; } = string.Empty;
    public string ContentType { get; private set; } = string.Empty;
    public long SizeBytes { get; private set; }
    public int SortOrder { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private LotImage()
    {
    }

    public static LotImage Create(
        Guid lotId,
        string fileName,
        string url,
        string contentType,
        long sizeBytes,
        int sortOrder,
        DateTimeOffset now)
    {
        return new LotImage
        {
            Id = Guid.NewGuid(),
            LotId = lotId,
            FileName = fileName,
            Url = url,
            ContentType = contentType,
            SizeBytes = sizeBytes,
            SortOrder = sortOrder,
            CreatedAt = now
        };
    }
}
