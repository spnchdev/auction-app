using Catalog.Application.Validators;
using Catalog.Contracts;
using FluentAssertions;

namespace AuctionPlatform.UnitTests.Catalog;

public sealed class UpdateLotValidatorTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);

    private sealed class FakeTimeProvider : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => FixedNow;
    }

    private static UpdateLotRequest CreateValidRequest(
        string title = "Vintage Leica M3 Camera",
        string description = "Classic rangefinder in working condition with original case.",
        Guid? categoryId = null,
        string itemCondition = "Vintage",
        Dictionary<string, string>? attributes = null,
        decimal startPrice = 500m,
        decimal bidStep = 25m,
        decimal? reservePrice = 700m,
        decimal? buyNowPrice = 1200m,
        DateTimeOffset? startsAt = null,
        DateTimeOffset? endsAt = null)
    {
        return new UpdateLotRequest(
            title,
            description,
            categoryId ?? Guid.NewGuid(),
            itemCondition,
            attributes ?? new Dictionary<string, string> { ["Brand"] = "Leica" },
            startPrice,
            bidStep,
            reservePrice,
            buyNowPrice,
            startsAt ?? FixedNow,
            endsAt ?? FixedNow.AddDays(3),
            true);
    }

    [Fact]
    public void Validate_ValidRequest_ShouldPass()
    {
        var validator = new UpdateLotRequestValidator(new FakeTimeProvider());

        validator.Validate(CreateValidRequest()).IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("  ab  ", false)]
    [InlineData("  abc  ", true)]
    public void Validate_Title_ShouldUseTrimmedLength(string title, bool expectedValid)
    {
        var validator = new UpdateLotRequestValidator(new FakeTimeProvider());

        validator.Validate(CreateValidRequest(title: title)).IsValid.Should().Be(expectedValid);
    }

    [Theory]
    [InlineData("  123456789  ", false)]
    [InlineData("  1234567890  ", true)]
    public void Validate_Description_ShouldUseTrimmedLength(string description, bool expectedValid)
    {
        var validator = new UpdateLotRequestValidator(new FakeTimeProvider());

        validator.Validate(CreateValidRequest(description: description)).IsValid.Should().Be(expectedValid);
    }

    [Theory]
    [InlineData("New", true)]
    [InlineData("ForParts", true)]
    [InlineData("999", false)]
    [InlineData("2", false)]
    [InlineData("Invalid", false)]
    public void Validate_ItemCondition_ShouldRejectNumericAndUnknownValues(string condition, bool expectedValid)
    {
        var validator = new UpdateLotRequestValidator(new FakeTimeProvider());

        validator.Validate(CreateValidRequest(itemCondition: condition)).IsValid.Should().Be(expectedValid);
    }

    [Fact]
    public void Validate_Attributes_ShouldRejectTooMany_EmptyKey_AndDuplicateCaseInsensitiveKeys()
    {
        var validator = new UpdateLotRequestValidator(new FakeTimeProvider());

        var twentyAttrs = Enumerable.Range(1, 20).ToDictionary(i => $"Attr{i}", i => $"Value{i}");
        validator.Validate(CreateValidRequest(attributes: twentyAttrs)).IsValid.Should().BeTrue();

        var twentyOneAttrs = Enumerable.Range(1, 21).ToDictionary(i => $"Attr{i}", i => $"Value{i}");
        validator.Validate(CreateValidRequest(attributes: twentyOneAttrs)).IsValid.Should().BeFalse();

        var emptyKey = new Dictionary<string, string> { [""] = "Value" };
        validator.Validate(CreateValidRequest(attributes: emptyKey)).IsValid.Should().BeFalse();

        var duplicateKeys = new Dictionary<string, string>
        {
            ["Material"] = "Brass",
            ["material"] = "Steel"
        };
        validator.Validate(CreateValidRequest(attributes: duplicateKeys)).IsValid.Should().BeFalse();
    }

    [Fact]
    public void Validate_ScheduleAndMonetaryBounds_ShouldEnforceLimits()
    {
        var validator = new UpdateLotRequestValidator(new FakeTimeProvider());

        validator.Validate(CreateValidRequest(startsAt: FixedNow.AddMinutes(-5))).IsValid.Should().BeTrue();
        validator.Validate(CreateValidRequest(startsAt: FixedNow.AddMinutes(-6))).IsValid.Should().BeFalse();

        validator.Validate(CreateValidRequest(endsAt: FixedNow.AddDays(365))).IsValid.Should().BeTrue();
        validator.Validate(CreateValidRequest(endsAt: FixedNow.AddDays(366))).IsValid.Should().BeFalse();

        validator.Validate(CreateValidRequest(startPrice: 100.123m, reservePrice: null, buyNowPrice: null)).IsValid.Should().BeFalse();
        validator.Validate(CreateValidRequest(buyNowPrice: 1_000_000_000m)).IsValid.Should().BeTrue();
        validator.Validate(CreateValidRequest(buyNowPrice: 1_000_000_000.01m)).IsValid.Should().BeFalse();
        validator.Validate(CreateValidRequest(startPrice: 500m, reservePrice: 800m, buyNowPrice: 750m)).IsValid.Should().BeFalse();
    }
}
