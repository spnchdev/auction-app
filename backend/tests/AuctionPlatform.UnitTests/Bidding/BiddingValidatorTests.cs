using Bidding.Application.Validators;
using Bidding.Contracts;
using FluentAssertions;

namespace AuctionPlatform.UnitTests.Bidding;

public sealed class BiddingValidatorTests
{
    [Theory]
    [InlineData(0, false)]
    [InlineData(-10, false)]
    [InlineData(0.01, true)]
    [InlineData(150.25, true)]
    [InlineData(150.255, false)] // > 2 decimal places
    [InlineData(0.001, false)] // > 2 decimal places
    [InlineData(1_000_000_000, true)]
    [InlineData(1_000_000_000.01, false)]
    public void PlaceBidRequestValidator_ShouldEnforcePositiveAmountScaleAndUpperBound(
        decimal amount,
        bool expectedValid)
    {
        var validator = new PlaceBidRequestValidator();

        var result = validator.Validate(new PlaceBidRequest(amount));

        result.IsValid.Should().Be(expectedValid);
    }

    [Fact]
    public void PlaceBidRequestValidator_ShouldIgnoreTrailingZerosInDecimalScale()
    {
        var validator = new PlaceBidRequestValidator();

        validator.Validate(new PlaceBidRequest(150.250m)).IsValid.Should().BeTrue();
        validator.Validate(new PlaceBidRequest(150.255m)).IsValid.Should().BeFalse();
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(-1, false)]
    [InlineData(0.01, true)]
    [InlineData(500.75, true)]
    [InlineData(500.755, false)] // > 2 decimal places
    [InlineData(0.009, false)] // > 2 decimal places
    [InlineData(1_000_000_000, true)]
    [InlineData(1_000_000_000.01, false)]
    public void PlaceProxyBidRequestValidator_ShouldEnforcePositiveMaxAmountScaleAndUpperBound(
        decimal maxAmount,
        bool expectedValid)
    {
        var validator = new PlaceProxyBidRequestValidator();

        var result = validator.Validate(new PlaceProxyBidRequest(maxAmount));

        result.IsValid.Should().Be(expectedValid);
    }

    [Fact]
    public void PlaceProxyBidRequestValidator_ShouldIgnoreTrailingZerosInDecimalScale()
    {
        var validator = new PlaceProxyBidRequestValidator();

        validator.Validate(new PlaceProxyBidRequest(500.750m)).IsValid.Should().BeTrue();
        validator.Validate(new PlaceProxyBidRequest(500.755m)).IsValid.Should().BeFalse();
    }
}
