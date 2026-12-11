using BuildingBlocks.Domain;
using FluentAssertions;
using Identity.Domain;

namespace AuctionPlatform.UnitTests.Identity;

public sealed class UserWalletTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Deposit_ShouldIncreaseBalance_AndCreateTransaction()
    {
        var user = User.Create("buyer@test.local", "hash", "Buyer One", null, Now);

        var tx = user.Deposit(500m, Now);

        user.Balance.Should().Be(500m);
        user.HeldBalance.Should().Be(0m);
        tx.Type.Should().Be(WalletTransactionType.Deposit);
        tx.Amount.Should().Be(500m);
    }

    [Fact]
    public void HoldFunds_WhenSufficientBalance_ShouldMoveFundsToHeldBalance()
    {
        var user = User.Create("buyer@test.local", "hash", "Buyer One", null, Now);
        var lotId = Guid.NewGuid();
        user.Deposit(500m, Now);

        var tx = user.HoldFunds(200m, lotId, Now);

        user.Balance.Should().Be(300m);
        user.HeldBalance.Should().Be(200m);
        tx.Type.Should().Be(WalletTransactionType.Hold);
        tx.LotId.Should().Be(lotId);
    }

    [Fact]
    public void HoldFunds_WhenInsufficientBalance_ShouldThrowDomainException()
    {
        var user = User.Create("buyer@test.local", "hash", "Buyer One", null, Now);
        user.Deposit(100m, Now);

        var act = () => user.HoldFunds(150m, Guid.NewGuid(), Now);

        act.Should().Throw<DomainException>()
            .Which.Code.Should().Be(ErrorCodes.InsufficientBalance);
    }

    [Fact]
    public void ReleaseFunds_ShouldReturnHeldBalanceToAvailableBalance()
    {
        var user = User.Create("buyer@test.local", "hash", "Buyer One", null, Now);
        var lotId = Guid.NewGuid();
        user.Deposit(500m, Now);
        user.HoldFunds(200m, lotId, Now);

        var tx = user.ReleaseFunds(200m, lotId, Now);

        user.Balance.Should().Be(500m);
        user.HeldBalance.Should().Be(0m);
        tx.Type.Should().Be(WalletTransactionType.Release);
    }

    [Fact]
    public void DebitHeldFunds_And_CreditPayout_ShouldPreserveAccounting()
    {
        var buyer = User.Create("buyer@test.local", "hash", "Buyer", null, Now);
        var seller = User.Create("seller@test.local", "hash", "Seller", null, Now);
        var lotId = Guid.NewGuid();
        buyer.Deposit(300m, Now);
        buyer.HoldFunds(220m, lotId, Now);

        buyer.DebitHeldFunds(220m, lotId, Now);
        seller.CreditPayout(220m, lotId, Now);

        buyer.Balance.Should().Be(80m);
        buyer.HeldBalance.Should().Be(0m);
        seller.Balance.Should().Be(220m);
    }
}
