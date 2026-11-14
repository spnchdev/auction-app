using FluentAssertions;
using Identity.Application.Validators;
using Identity.Contracts;

namespace AuctionPlatform.UnitTests.Identity;

public sealed class IdentityValidatorTests
{
    [Theory]
    [InlineData("short1A", false)]
    [InlineData("alllowercase1", false)]
    [InlineData("ALLUPPERCASE1", false)]
    [InlineData("NoDigitsHere", false)]
    [InlineData("ValidPass1", true)]
    public void RegisterRequestValidator_ShouldEnforcePasswordComplexity(string password, bool expectedValid)
    {
        var validator = new RegisterRequestValidator();
        var request = new RegisterRequest("user@test.local", password, "Test User");

        var result = validator.Validate(request);

        result.IsValid.Should().Be(expectedValid);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(-10, false)]
    [InlineData(100, true)]
    public void DepositRequestValidator_ShouldRequirePositiveAmount(decimal amount, bool expectedValid)
    {
        var validator = new DepositRequestValidator();

        var result = validator.Validate(new DepositRequest(amount));

        result.IsValid.Should().Be(expectedValid);
    }
}
