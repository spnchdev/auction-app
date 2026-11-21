using Bidding.Domain;
using FluentAssertions;

namespace AuctionPlatform.UnitTests.Bidding;

public sealed class SoftClosePolicyTests
{
    [Fact]
    public void Evaluate_WithinFiveMinutes_ShouldExtendToNowPlusFiveMinutes()
    {
        var now = new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);
        var endsAt = now.AddMinutes(2);

        var (newEndsAt, extended) = SoftClosePolicy.Evaluate(true, endsAt, now);

        extended.Should().BeTrue();
        newEndsAt.Should().Be(now.AddMinutes(5));
    }

    [Fact]
    public void Evaluate_AtOrAboveFiveMinutes_ShouldNotExtend()
    {
        var now = new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);
        var endsAt = now.AddMinutes(5);

        var (newEndsAt, extended) = SoftClosePolicy.Evaluate(true, endsAt, now);

        extended.Should().BeFalse();
        newEndsAt.Should().Be(endsAt);
    }

    [Fact]
    public void Evaluate_WhenDisabledOrExpired_ShouldNotExtend()
    {
        var now = new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);

        var (disabledEnd, disabledExt) = SoftClosePolicy.Evaluate(false, now.AddMinutes(1), now);
        disabledExt.Should().BeFalse();
        disabledEnd.Should().Be(now.AddMinutes(1));

        var (expiredEnd, expiredExt) = SoftClosePolicy.Evaluate(true, now.AddSeconds(-5), now);
        expiredExt.Should().BeFalse();
        expiredEnd.Should().Be(now.AddSeconds(-5));
    }
}
