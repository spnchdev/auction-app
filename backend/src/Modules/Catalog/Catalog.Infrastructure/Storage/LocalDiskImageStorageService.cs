using Catalog.Application.Abstractions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace Catalog.Infrastructure.Storage;

internal sealed class LocalDiskImageStorageService : IImageStorageService
{
    private readonly string _uploadsRoot;

    public LocalDiskImageStorageService(IHostEnvironment environment, IConfiguration configuration)
    {
        var configured = configuration["Uploads:RootPath"];
        _uploadsRoot = string.IsNullOrWhiteSpace(configured)
            ? Path.Combine(environment.ContentRootPath, "uploads")
            : configured;
    }

    public async Task<(string FileName, string PublicUrl)> SaveLotImageAsync(
        Guid lotId,
        string normalizedExtension,
        Stream content,
        CancellationToken ct = default)
    {
        var lotDir = Path.Combine(_uploadsRoot, "lots", lotId.ToString("D"));
        Directory.CreateDirectory(lotDir);

        var fileName = $"{Guid.NewGuid():N}{normalizedExtension}";
        var fullPath = Path.Combine(lotDir, fileName);

        await using var fileStream = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await content.CopyToAsync(fileStream, ct);

        return (fileName, $"/uploads/lots/{lotId:D}/{fileName}");
    }

    public Task DeleteLotImageAsync(Guid lotId, string fileName, CancellationToken ct = default)
    {
        var safeFileName = Path.GetFileName(fileName);
        var fullPath = Path.Combine(_uploadsRoot, "lots", lotId.ToString("D"), safeFileName);
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }

        return Task.CompletedTask;
    }
}
