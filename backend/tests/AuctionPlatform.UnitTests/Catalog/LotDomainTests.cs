using BuildingBlocks.Domain;
using Catalog.Domain;
using FluentAssertions;

namespace AuctionPlatform.UnitTests.Catalog;

public sealed class LotDomainTests
{
    [Fact]
    public void Create_WithFutureStart_ShouldBeScheduled_AndWithCurrentStart_ShouldBeActive()
    {
        var now = new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);

        var scheduled = Lot.Create(
            Guid.NewGuid(), Guid.NewGuid(), "Scheduled Lot", "Detailed description here.",
            ItemCondition.New, null, 100m, 10m, null, null,
            now.AddHours(2), now.AddHours(10), true, now);

        scheduled.Status.Should().Be(LotStatus.Scheduled);
        scheduled.MinNextBid.Should().Be(100m);

        var active = Lot.Create(
            Guid.NewGuid(), Guid.NewGuid(), "Active Lot", "Detailed description here.",
            ItemCondition.LikeNew, null, 100m, 10m, null, null,
            null, now.AddHours(10), true, now);

        active.Status.Should().Be(LotStatus.Active);
        active.CurrentPrice.Should().Be(100m);
    }

    [Fact]
    public void IncrementViews_ShouldIncreaseViewsCountAndUpdatePopularity()
    {
        var now = new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);
        var lot = Lot.Create(
            Guid.NewGuid(), Guid.NewGuid(), "Watch", "Detailed description here.",
            ItemCondition.Used, null, 100m, 10m, null, null,
            null, now.AddHours(2), true, now);

        lot.IncrementViews(now);

        lot.ViewsCount.Should().Be(1);
        lot.PopularityScore.Should().BeGreaterThan(0);
    }

    [Fact]
    public void Cancel_ScheduledLot_ShouldSucceed_AndSoldLot_ShouldThrow()
    {
        var now = new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);
        var lot = Lot.Create(
            Guid.NewGuid(), Guid.NewGuid(), "Watch", "Detailed description here.",
            ItemCondition.Used, null, 100m, 10m, null, null,
            now.AddHours(1), now.AddHours(5), true, now);

        lot.Cancel();
        lot.Status.Should().Be(LotStatus.Cancelled);

        var act = () => lot.Cancel();
        act.Should().Throw<DomainException>().Which.Code.Should().Be(ErrorCodes.AuctionNotActive);
    }
}
