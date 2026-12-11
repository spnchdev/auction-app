using Catalog.Application.Validators;
using Catalog.Contracts;
using FluentAssertions;

namespace AuctionPlatform.UnitTests.Catalog;

public sealed class CreateLotValidatorTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);

    private sealed class FakeTimeProvider : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => FixedNow;
    }

    private static CreateLotRequest CreateValidRequest(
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
        return new CreateLotRequest(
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
        var validator = new CreateLotRequestValidator(new FakeTimeProvider());
        var request = CreateValidRequest();

        var result = validator.Validate(request);
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_InvalidPricesAndDuration_ShouldFail()
    {
        var validator = new CreateLotRequestValidator(new FakeTimeProvider());
        var request = new CreateLotRequest(
            "ab",
            "short",
            Guid.Empty,
            "BrokenEnum",
            null,
            0m,
            -5m,
            10m,
            5m,
            FixedNow,
            FixedNow.AddSeconds(10),
            true);

        var result = validator.Validate(request);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().HaveCountGreaterThanOrEqualTo(6);
    }

    [Theory]
    [InlineData("New", true)]
    [InlineData("LikeNew", true)]
    [InlineData("used", true)]
    [InlineData("Vintage", true)]
    [InlineData("ForParts", true)]
    [InlineData("999", false)]
    [InlineData("0", false)]
    [InlineData("1", false)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    public void Validate_ItemCondition_ShouldRejectNumericAndUnknownValues(string condition, bool expectedValid)
    {
        var validator = new CreateLotRequestValidator(new FakeTimeProvider());
        var request = CreateValidRequest(itemCondition: condition);

        validator.Validate(request).IsValid.Should().Be(expectedValid);
    }

    [Fact]
    public void Validate_Attributes_ShouldEnforceMax20_ValidKeysAndValues_AndUniqueCaseInsensitiveKeys()
    {
        var validator = new CreateLotRequestValidator(new FakeTimeProvider());

        var twentyAttrs = Enumerable.Range(1, 20).ToDictionary(i => $"Key{i}", i => $"Val{i}");
        validator.Validate(CreateValidRequest(attributes: twentyAttrs)).IsValid.Should().BeTrue();

        var twentyOneAttrs = Enumerable.Range(1, 21).ToDictionary(i => $"Key{i}", i => $"Val{i}");
        validator.Validate(CreateValidRequest(attributes: twentyOneAttrs)).IsValid.Should().BeFalse();

        var emptyKey = new Dictionary<string, string> { ["   "] = "Leica" };
        validator.Validate(CreateValidRequest(attributes: emptyKey)).IsValid.Should().BeFalse();

        var keyTooLong = new Dictionary<string, string> { [new string('k', 61)] = "Leica" };
        validator.Validate(CreateValidRequest(attributes: keyTooLong)).IsValid.Should().BeFalse();

        var emptyValue = new Dictionary<string, string> { ["Brand"] = "   " };
        validator.Validate(CreateValidRequest(attributes: emptyValue)).IsValid.Should().BeFalse();

        var valueTooLong = new Dictionary<string, string> { ["Brand"] = new string('v', 301) };
        validator.Validate(CreateValidRequest(attributes: valueTooLong)).IsValid.Should().BeFalse();

        var duplicateCaseInsensitive = new Dictionary<string, string>
        {
            ["Brand"] = "Leica",
            ["brand"] = "Canon"
        };
        validator.Validate(CreateValidRequest(attributes: duplicateCaseInsensitive)).IsValid.Should().BeFalse();

        var duplicateTrimmedCaseInsensitive = new Dictionary<string, string>
        {
            [" Brand "] = "Leica",
            ["brand"] = "Canon"
        };
        validator.Validate(CreateValidRequest(attributes: duplicateTrimmedCaseInsensitive)).IsValid.Should().BeFalse();
    }

    [Fact]
    public void Validate_ScheduleBounds_ShouldEnforcePastGraceAndMax365Days()
    {
        var validator = new CreateLotRequestValidator(new FakeTimeProvider());

        // StartsAt within 5 minute grace window
        validator.Validate(CreateValidRequest(startsAt: FixedNow.AddMinutes(-5))).IsValid.Should().BeTrue();

        // StartsAt more than 5 minutes in the past
        validator.Validate(CreateValidRequest(startsAt: FixedNow.AddMinutes(-5).AddSeconds(-1))).IsValid.Should().BeFalse();

        // EndsAt exactly 365 days in the future
        validator.Validate(CreateValidRequest(endsAt: FixedNow.AddDays(365))).IsValid.Should().BeTrue();

        // EndsAt beyond 365 days in the future
        validator.Validate(CreateValidRequest(endsAt: FixedNow.AddDays(365).AddSeconds(1))).IsValid.Should().BeFalse();

        // EndsAt less than 1 minute after StartsAt
        var futureStart = FixedNow.AddHours(2);
        validator.Validate(CreateValidRequest(startsAt: futureStart, endsAt: futureStart.AddSeconds(59))).IsValid.Should().BeFalse();
        validator.Validate(CreateValidRequest(startsAt: futureStart, endsAt: futureStart.AddMinutes(1))).IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_MonetaryBoundsAndScale_ShouldEnforceTwoDecimalsAndOneBillionCap()
    {
        var validator = new CreateLotRequestValidator(new FakeTimeProvider());

        validator.Validate(CreateValidRequest(startPrice: 10.123m, reservePrice: null, buyNowPrice: null)).IsValid.Should().BeFalse();
        validator.Validate(CreateValidRequest(bidStep: 1.005m)).IsValid.Should().BeFalse();
        validator.Validate(CreateValidRequest(reservePrice: 700.999m)).IsValid.Should().BeFalse();
        validator.Validate(CreateValidRequest(buyNowPrice: 1200.001m)).IsValid.Should().BeFalse();

        validator.Validate(CreateValidRequest(startPrice: 10.500m, bidStep: 5.000m, reservePrice: 10.500m, buyNowPrice: 20.000m))
            .IsValid.Should().BeTrue();

        validator.Validate(CreateValidRequest(
                startPrice: 1_000_000_000m,
                bidStep: 1_000_000_000m,
                reservePrice: 1_000_000_000m,
                buyNowPrice: null))
            .IsValid.Should().BeTrue();

        validator.Validate(CreateValidRequest(
                startPrice: 1_000_000_000.01m,
                reservePrice: null,
                buyNowPrice: null))
            .IsValid.Should().BeFalse();

        validator.Validate(CreateValidRequest(buyNowPrice: 1_000_000_000.01m)).IsValid.Should().BeFalse();
    }
}
