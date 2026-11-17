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

    [Fact]
    public void Validate_ValidRequest_ShouldPass()
    {
        var validator = new CreateLotRequestValidator(new FakeTimeProvider());
        var request = new CreateLotRequest(
            "Vintage Leica M3 Camera",
            "Classic rangefinder in working condition with original case.",
            Guid.NewGuid(),
            "Vintage",
            new Dictionary<string, string> { ["Brand"] = "Leica" },
            500m,
            25m,
            700m,
            1200m,
            FixedNow,
            FixedNow.AddDays(3),
            true);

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
}
