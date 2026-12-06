namespace Catalog.Application.Abstractions;

/// <summary>
/// Stores validated lot image streams and returns their sanitized filename and public URL.
/// </summary>
public interface IImageStorageService
{
    Task<(string FileName, string PublicUrl)> SaveLotImageAsync(
        Guid lotId,
        string normalizedExtension,
        Stream content,
        CancellationToken ct = default);

    Task DeleteLotImageAsync(Guid lotId, string fileName, CancellationToken ct = default);
}
