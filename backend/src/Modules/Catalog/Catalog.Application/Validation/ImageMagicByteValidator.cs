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

    private static ReadOnlySpan<byte> JpegMagic => [0xFF, 0xD8, 0xFF];
    private static ReadOnlySpan<byte> PngMagic => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static ReadOnlySpan<byte> RiffMagic => "RIFF"u8;
    private static ReadOnlySpan<byte> WebpMagic => "WEBP"u8;

    private static string? DetectContentType(ReadOnlySpan<byte> header)
    {
        if (header.StartsWith(JpegMagic))
        {
            return "image/jpeg";
        }

        if (header.StartsWith(PngMagic))
        {
            return "image/png";
        }

        if (header.Length >= 12 && header.StartsWith(RiffMagic) && header[8..12].SequenceEqual(WebpMagic))
        {
            return "image/webp";
        }

        return null;
    }
}

public sealed record ValidatedImageInfo(string NormalizedExtension, string ContentType);
