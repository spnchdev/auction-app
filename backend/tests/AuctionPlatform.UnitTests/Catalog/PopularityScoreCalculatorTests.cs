using Catalog.Domain;
using FluentAssertions;

namespace AuctionPlatform.UnitTests.Catalog;

public sealed class PopularityScoreCalculatorTests
{
    [Fact]
    public void Calculate_ShouldWeightBidsFiveTimesHigherThanViews()
    {
        var now = new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);
        var endsAt = now.AddHours(4);

        var score = PopularityScoreCalculator.Calculate(bidsCount: 3, viewsCount: 5, endsAt, now);

        // (5 * 3 + 1 * 5) / 4^1.5 = 20 / 8 = 2.5
        score.Should().BeApproximately(2.5, 1e-9);
    }

    [Fact]
    public void Calculate_NearOrPastExpiry_ShouldUseEpsilonFloor()
    {
        var now = new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);
        var endsAt = now.AddMinutes(-2);

        var score = PopularityScoreCalculator.Calculate(bidsCount: 2, viewsCount: 0, endsAt, now);
        var expected = 10.0 / Math.Pow(PopularityScoreCalculator.EpsilonHours, 1.5);

        score.Should().BeApproximately(expected, 1e-6);
    }
}
