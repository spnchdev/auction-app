using BuildingBlocks.Domain;
using Catalog.Application.Validation;
using FluentAssertions;

namespace AuctionPlatform.UnitTests.Catalog;

public sealed class ImageMagicByteValidatorTests
{
    [Fact]
    public void Validate_ValidJpegPngWebp_ShouldSucceedAndResetPosition()
    {
        using var jpeg = new MemoryStream([0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10]);
        var jpegInfo = ImageMagicByteValidator.Validate("photo.JPG", jpeg.Length, jpeg);
        jpegInfo.NormalizedExtension.Should().Be(".jpg");
        jpegInfo.ContentType.Should().Be("image/jpeg");
        jpeg.Position.Should().Be(0);

        using var png = new MemoryStream([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00]);
        var pngInfo = ImageMagicByteValidator.Validate("photo.png", png.Length, png);
        pngInfo.NormalizedExtension.Should().Be(".png");
        pngInfo.ContentType.Should().Be("image/png");

        using var webp = new MemoryStream([(byte)'R', (byte)'I', (byte)'F', (byte)'F', 0x00, 0x00, 0x00, 0x00, (byte)'W', (byte)'E', (byte)'B', (byte)'P']);
        var webpInfo = ImageMagicByteValidator.Validate("photo.webp", webp.Length, webp);
        webpInfo.NormalizedExtension.Should().Be(".webp");
        webpInfo.ContentType.Should().Be("image/webp");
    }

    [Fact]
    public void Validate_SpoofedMagicBytes_ShouldThrowInvalidFile()
    {
        using var spoofed = new MemoryStream("not really a png"u8.ToArray());

        var act = () => ImageMagicByteValidator.Validate("fake.png", spoofed.Length, spoofed);

        act.Should().Throw<DomainException>()
            .Which.Code.Should().Be(ErrorCodes.InvalidFile);
    }

    [Fact]
    public void Validate_OversizedFile_ShouldThrowInvalidFile()
    {
        using var stream = new MemoryStream([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);

        var act = () => ImageMagicByteValidator.Validate(
            "huge.png",
            ImageMagicByteValidator.MaxFileSizeBytes + 1,
            stream);

        act.Should().Throw<DomainException>()
            .Which.Code.Should().Be(ErrorCodes.InvalidFile);
    }

    [Fact]
    public void Validate_DisallowedExtensionOrEmpty_ShouldThrowInvalidFile()
    {
        using var stream = new MemoryStream([0x47, 0x49, 0x46, 0x38]);

        var extAct = () => ImageMagicByteValidator.Validate("anim.gif", stream.Length, stream);
        extAct.Should().Throw<DomainException>().Which.Code.Should().Be(ErrorCodes.InvalidFile);

        using var empty = new MemoryStream();
        var emptyAct = () => ImageMagicByteValidator.Validate("empty.png", 0, empty);
        emptyAct.Should().Throw<DomainException>().Which.Code.Should().Be(ErrorCodes.InvalidFile);
    }
}
