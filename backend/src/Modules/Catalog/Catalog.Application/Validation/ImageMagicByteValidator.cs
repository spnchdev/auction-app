using BuildingBlocks.Domain;

namespace Catalog.Application.Validation;

/// <summary>
/// Validates uploaded image files by size, extension, and binary magic bytes.
/// </summary>
public static class ImageMagicByteValidator
{
    public const long MaxFileSizeBytes = 5 * 1024 * 1024;

    public static ValidatedImageInfo Validate(string originalFileName, long length, Stream content)
    {
        if (length <= 0 || length > MaxFileSizeBytes)
        {
            throw new DomainException(
                $"Image '{originalFileName}' must be between 1 byte and 5 MB.",
                ErrorCodes.InvalidFile,
                400);
        }

        var ext = Path.GetExtension(originalFileName).ToLowerInvariant();
        if (ext is not (".jpg" or ".jpeg" or ".png" or ".webp"))
        {
            throw new DomainException(
                $"File extension '{ext}' is not supported. Allowed: .jpg, .jpeg, .png, .webp.",
                ErrorCodes.InvalidFile,
                400);
        }

        Span<byte> header = stackalloc byte[12];
        var bytesRead = ReadHeader(content, header);

        var detectedContentType = DetectContentType(header[..bytesRead]);
        var expectedContentType = ext switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => null
        };

        if (detectedContentType is null || detectedContentType != expectedContentType)
        {
            throw new DomainException(
                $"File '{originalFileName}' failed magic-byte verification.",
                ErrorCodes.InvalidFile,
                400);
        }

        if (content.CanSeek)
        {
            content.Position = 0;
        }

        return new ValidatedImageInfo(ext, detectedContentType);
    }

    private static int ReadHeader(Stream content, Span<byte> buffer)
    {
        if (content.CanSeek)
        {
            content.Position = 0;
        }

        var totalRead = 0;
        while (totalRead < buffer.Length)
        {
            var read = content.Read(buffer[totalRead..]);
            if (read == 0)
            {
                break;
            }
            totalRead += read;
        }

        return totalRead;
    }

    private static string? DetectContentType(ReadOnlySpan<byte> header)
    {
        if (header.Length >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
        {
            return "image/jpeg";
        }

        if (header.Length >= 8 &&
            header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47 &&
            header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A)
        {
            return "image/png";
        }

        if (header.Length >= 12 &&
            header[0] == (byte)'R' && header[1] == (byte)'I' && header[2] == (byte)'F' && header[3] == (byte)'F' &&
            header[8] == (byte)'W' && header[9] == (byte)'E' && header[10] == (byte)'B' && header[11] == (byte)'P')
        {
            return "image/webp";
        }

        return null;
    }
}

public sealed record ValidatedImageInfo(string NormalizedExtension, string ContentType);
