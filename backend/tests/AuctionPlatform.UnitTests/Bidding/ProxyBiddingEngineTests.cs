using Bidding.Domain;
using BuildingBlocks.Domain;
using FluentAssertions;

namespace AuctionPlatform.UnitTests.Bidding;

public sealed class ProxyBiddingEngineTests
{
    [Fact]
    public void WorkedTrace_Alice200_Bob120_Charlie250_ShouldResolveExactPrices()
    {
        var alice = Guid.NewGuid();
        var bob = Guid.NewGuid();
        var charlie = Guid.NewGuid();

        // 1. Alice sets proxy Max = 200 on $100 / $10 lot
        var r1 = ProxyBiddingEngine.ResolveProxyBid(100m, 10m, 100m, null, null, alice, 200m);
        r1.NewWinnerId.Should().Be(alice);
        r1.NewPrice.Should().Be(100m);
        r1.ChallengerProxyActive.Should().BeTrue();

        // 2. Bob places manual bid $120 -> Alice auto-bids $130
        var r2 = ProxyBiddingEngine.ResolveManualBid(100m, 10m, r1.NewPrice, r1.NewWinnerId, 200m, bob, 120m);
        r2.NewWinnerId.Should().Be(alice);
        r2.NewPrice.Should().Be(130m);
        r2.OutbidUserId.Should().Be(bob);
        r2.BidderKeepsHold.Should().BeFalse();
        r2.BidsToRecord.Should().HaveCount(2);

        // 3. Charlie sets proxy Max = 250 -> wins at min(250, 200 + 10) = 210
        var r3 = ProxyBiddingEngine.ResolveProxyBid(100m, 10m, r2.NewPrice, r2.NewWinnerId, 200m, charlie, 250m);
        r3.NewWinnerId.Should().Be(charlie);
        r3.NewPrice.Should().Be(210m);
        r3.DeactivateLeaderProxy.Should().BeTrue();
        r3.OutbidUserId.Should().Be(alice);
    }

    [Fact]
    public void ResolveProxyBid_ExactTie_ShouldFavorEarlierLeader()
    {
        var alice = Guid.NewGuid();
        var bob = Guid.NewGuid();

        var result = ProxyBiddingEngine.ResolveProxyBid(100m, 10m, 100m, alice, 200m, bob, 200m);

        result.NewWinnerId.Should().Be(alice);
        result.NewPrice.Should().Be(200m);
        result.ChallengerProxyActive.Should().BeFalse();
        result.DeactivateLeaderProxy.Should().BeFalse();
        result.OutbidUserId.Should().Be(bob);
    }

    [Fact]
    public void ResolveProxyBid_LeaderRaisingOwnLimit_ShouldNotIncreasePrice()
    {
        var alice = Guid.NewGuid();

        var result = ProxyBiddingEngine.ResolveProxyBid(100m, 10m, 130m, alice, 200m, alice, 300m);

        result.IsLeaderLimitIncreaseOnly.Should().BeTrue();
        result.NewPrice.Should().Be(130m);
        result.BidsToRecord.Should().BeEmpty();
        result.OutbidUserId.Should().BeNull();
    }

    [Fact]
    public void ResolveManualBid_TooLowOrAlreadyLeader_ShouldThrowDomainException()
    {
        var alice = Guid.NewGuid();
        var bob = Guid.NewGuid();

        var lowAct = () => ProxyBiddingEngine.ResolveManualBid(100m, 10m, 100m, alice, null, bob, 105m);
        lowAct.Should().Throw<DomainException>().Which.Code.Should().Be(ErrorCodes.BidTooLow);

        var selfAct = () => ProxyBiddingEngine.ResolveManualBid(100m, 10m, 100m, alice, null, alice, 110m);
        selfAct.Should().Throw<DomainException>().Which.Code.Should().Be(ErrorCodes.AlreadyHighestBidder);
    }
}
