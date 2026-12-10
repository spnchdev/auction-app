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

    [Fact]
    public void RegisterRequestValidator_ShouldEnforcePasswordMaxLength128()
    {
        var validator = new RegisterRequestValidator();
        var maxValidPassword = "Aa1" + new string('a', 125);
        var tooLongPassword = "Aa1" + new string('a', 126);

        validator.Validate(new RegisterRequest("user@test.com", maxValidPassword, "Test User")).IsValid.Should().BeTrue();
        validator.Validate(new RegisterRequest("user@test.com", tooLongPassword, "Test User")).IsValid.Should().BeFalse();
    }

    [Theory]
    [InlineData("user@test.com", true)]
    [InlineData("user@sub.domain.org", true)]
    [InlineData("user@localhost", false)]
    [InlineData("user@domain.", false)]
    [InlineData("user@.com", false)]
    [InlineData("", false)]
    public void RegisterRequestValidator_ShouldRequireEmailWithDomainTld(string email, bool expectedValid)
    {
        var validator = new RegisterRequestValidator();
        var request = new RegisterRequest(email, "ValidPass1", "Test User");

        var result = validator.Validate(request);

        result.IsValid.Should().Be(expectedValid);
    }

    [Fact]
    public void RegisterRequestValidator_ShouldEnforceEmailMaxLength255()
    {
        var validator = new RegisterRequestValidator();
        var validEmail = new string('a', 246) + "@test.com"; // 255 chars
        var tooLongEmail = new string('a', 247) + "@test.com"; // 256 chars

        validator.Validate(new RegisterRequest(validEmail, "ValidPass1", "Test User")).IsValid.Should().BeTrue();
        validator.Validate(new RegisterRequest(tooLongEmail, "ValidPass1", "Test User")).IsValid.Should().BeFalse();
    }

    [Theory]
    [InlineData("", false)]
    [InlineData("   ", false)]
    [InlineData(" a ", false)]
    [InlineData("  Al  ", true)]
    public void RegisterRequestValidator_ShouldEnforceTrimmedFullNameBounds(string fullName, bool expectedValid)
    {
        var validator = new RegisterRequestValidator();
        var request = new RegisterRequest("user@test.com", "ValidPass1", fullName);

        var result = validator.Validate(request);

        result.IsValid.Should().Be(expectedValid);
    }

    [Fact]
    public void RegisterRequestValidator_ShouldAllowPaddedFullNameOfTrimmedLength150_AndReject151()
    {
        var validator = new RegisterRequestValidator();
        var padded150 = $"  {new string('a', 150)}  ";
        var tooLong151 = new string('a', 151);

        validator.Validate(new RegisterRequest("user@test.com", "ValidPass1", padded150)).IsValid.Should().BeTrue();
        validator.Validate(new RegisterRequest("user@test.com", "ValidPass1", tooLong151)).IsValid.Should().BeFalse();
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("", true)]
    [InlineData("   ", true)]
    [InlineData("1234567", true)]
    [InlineData("+380 (50) 123-4567", true)]
    [InlineData("+12345678901234567890123456789", true)] // 30 chars
    [InlineData("123456", false)] // < 7 chars
    [InlineData("123-abc-7890", false)]
    [InlineData("+123+456789", false)]
    [InlineData("1234567890123456789012345678901", false)] // 31 chars > max 30
    public void RegisterRequestValidator_ShouldValidatePhoneFormatAndMaxLength(string? phone, bool expectedValid)
    {
        var validator = new RegisterRequestValidator();
        var request = new RegisterRequest("user@test.com", "ValidPass1", "Test User", phone);

        var result = validator.Validate(request);

        result.IsValid.Should().Be(expectedValid);
    }

    [Fact]
    public void LoginRequestValidator_ShouldValidateEmailAndPasswordLimits()
    {
        var validator = new LoginRequestValidator();

        validator.Validate(new LoginRequest("user@test.com", "ValidPass1")).IsValid.Should().BeTrue();
        validator.Validate(new LoginRequest("", "ValidPass1")).IsValid.Should().BeFalse();
        validator.Validate(new LoginRequest("user@test.com", "")).IsValid.Should().BeFalse();
        validator.Validate(new LoginRequest("user@test.com", new string('a', 129))).IsValid.Should().BeFalse();
    }

    [Theory]
    [InlineData(" a ", null, false)]
    [InlineData("  AB  ", "+380 (50) 123-4567", true)]
    [InlineData("Valid Name", "123456", false)]
    [InlineData("Valid Name", "1234567890123456789012345678901", false)]
    [InlineData("Valid Name", null, true)]
    public void UpdateProfileRequestValidator_ShouldValidateTrimmedFullNameAndPhone(
        string fullName,
        string? phone,
        bool expectedValid)
    {
        var validator = new UpdateProfileRequestValidator();
        var request = new UpdateProfileRequest(fullName, phone);

        var result = validator.Validate(request);

        result.IsValid.Should().Be(expectedValid);
    }

    [Fact]
    public void UpdateProfileRequestValidator_ShouldEnforceTrimmedFullNameMax150()
    {
        var validator = new UpdateProfileRequestValidator();

        validator.Validate(new UpdateProfileRequest($" {new string('a', 150)} ", null)).IsValid.Should().BeTrue();
        validator.Validate(new UpdateProfileRequest(new string('a', 151), null)).IsValid.Should().BeFalse();
    }

    [Fact]
    public void ChangePasswordRequestValidator_ShouldRequireNewPasswordDifferentFromCurrent()
    {
        var validator = new ChangePasswordRequestValidator();

        validator.Validate(new ChangePasswordRequest("ValidPass1", "ValidPass1")).IsValid.Should().BeFalse();
        validator.Validate(new ChangePasswordRequest("ValidPass1", "ValidPass2")).IsValid.Should().BeTrue();
        validator.Validate(new ChangePasswordRequest("", "ValidPass2")).IsValid.Should().BeFalse();
        validator.Validate(new ChangePasswordRequest("ValidPass1", "Aa1" + new string('a', 126))).IsValid.Should().BeFalse();
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(-10, false)]
    [InlineData(0.01, true)]
    [InlineData(100, true)]
    [InlineData(10.50, true)]
    [InlineData(10.123, false)] // > 2 decimal places
    [InlineData(0.001, false)] // > 2 decimal places
    [InlineData(1_000_000, true)]
    [InlineData(1_000_000.01, false)]
    public void DepositRequestValidator_ShouldValidateBoundsAndDecimalScale(decimal amount, bool expectedValid)
    {
        var validator = new DepositRequestValidator();

        var result = validator.Validate(new DepositRequest(amount));

        result.IsValid.Should().Be(expectedValid);
    }

    [Fact]
    public void DepositRequestValidator_ShouldIgnoreTrailingZerosInDecimalScale()
    {
        var validator = new DepositRequestValidator();

        validator.Validate(new DepositRequest(10.500m)).IsValid.Should().BeTrue();
        validator.Validate(new DepositRequest(10.120m)).IsValid.Should().BeTrue();
        validator.Validate(new DepositRequest(10.123m)).IsValid.Should().BeFalse();
    }
}
