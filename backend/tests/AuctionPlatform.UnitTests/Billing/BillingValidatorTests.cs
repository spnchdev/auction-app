using Billing.Application.Validators;
using Billing.Contracts;
using FluentAssertions;

namespace AuctionPlatform.UnitTests.Billing;

public sealed class BillingValidatorTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);

    private sealed class FakeTimeProvider : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => FixedNow;
    }

    private static PayInvoiceRequest CreateValidPayRequest(
        string cardholderName = "Alice Buyer",
        string email = "buyer@example.com",
        string cardNumber = "4111111111111111",
        string expiry = "12/26",
        string cvv = "123")
    {
        return new PayInvoiceRequest(cardholderName, email, cardNumber, expiry, cvv);
    }

    [Fact]
    public void PayInvoiceRequestValidator_ValidRequest_ShouldPass()
    {
        var validator = new PayInvoiceRequestValidator(new FakeTimeProvider());

        validator.Validate(CreateValidPayRequest()).IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("4111111111111111", true)] // 16 digits, valid Luhn
    [InlineData("4111-1111-1111-1111", true)] // hyphens allowed
    [InlineData("4111 1111 1111 1111", true)] // spaces allowed
    [InlineData("4000000000006", true)] // 13 digits, valid Luhn
    [InlineData("4000000000000000006", true)] // 19 digits, valid Luhn
    [InlineData("4111111111111112", false)] // Luhn failure
    [InlineData("400000000006", false)] // 12 digits < 13
    [InlineData("40000000000000000006", false)] // 20 digits > 19
    [InlineData("411111111111111a", false)] // invalid character
    [InlineData("4111.1111.1111.1111", false)] // invalid separator
    [InlineData("", false)]
    public void PayInvoiceRequestValidator_CardNumber_ShouldEnforceFormatLengthAndLuhn(
        string cardNumber,
        bool expectedValid)
    {
        var validator = new PayInvoiceRequestValidator(new FakeTimeProvider());

        validator.Validate(CreateValidPayRequest(cardNumber: cardNumber)).IsValid.Should().Be(expectedValid);
    }

    [Theory]
    [InlineData("12/26", true)] // current month is valid through end of month
    [InlineData("01/27", true)] // future month/year
    [InlineData("12/30", true)]
    [InlineData("11/26", false)] // expired previous month
    [InlineData("12/25", false)] // expired previous year
    [InlineData("00/27", false)] // invalid month
    [InlineData("13/27", false)] // invalid month
    [InlineData("12-27", false)] // wrong separator
    [InlineData("12/2027", false)] // wrong year format
    [InlineData("", false)]
    public void PayInvoiceRequestValidator_Expiry_ShouldEnforceFormatAndFutureDate(
        string expiry,
        bool expectedValid)
    {
        var validator = new PayInvoiceRequestValidator(new FakeTimeProvider());

        validator.Validate(CreateValidPayRequest(expiry: expiry)).IsValid.Should().Be(expectedValid);
    }

    [Theory]
    [InlineData("", false)]
    [InlineData("   ", false)]
    [InlineData(" A ", false)]
    [InlineData(" Al ", true)]
    public void PayInvoiceRequestValidator_CardholderName_ShouldUseTrimmedLength(
        string cardholderName,
        bool expectedValid)
    {
        var validator = new PayInvoiceRequestValidator(new FakeTimeProvider());

        validator.Validate(CreateValidPayRequest(cardholderName: cardholderName)).IsValid.Should().Be(expectedValid);
    }

    [Fact]
    public void PayInvoiceRequestValidator_CardholderName_ShouldEnforceTrimmedMax150()
    {
        var validator = new PayInvoiceRequestValidator(new FakeTimeProvider());

        validator.Validate(CreateValidPayRequest(cardholderName: $"  {new string('A', 150)}  ")).IsValid.Should().BeTrue();
        validator.Validate(CreateValidPayRequest(cardholderName: new string('A', 151))).IsValid.Should().BeFalse();
    }

    [Theory]
    [InlineData("buyer@example.com", true)]
    [InlineData("buyer@localhost", false)]
    [InlineData("buyer@example.", false)]
    [InlineData("", false)]
    public void PayInvoiceRequestValidator_Email_ShouldRequireDomainTld(string email, bool expectedValid)
    {
        var validator = new PayInvoiceRequestValidator(new FakeTimeProvider());

        validator.Validate(CreateValidPayRequest(email: email)).IsValid.Should().Be(expectedValid);
    }

    [Theory]
    [InlineData("123", true)]
    [InlineData("1234", true)]
    [InlineData("12", false)]
    [InlineData("12345", false)]
    [InlineData("abc", false)]
    public void PayInvoiceRequestValidator_Cvv_ShouldRequireThreeOrFourDigits(string cvv, bool expectedValid)
    {
        var validator = new PayInvoiceRequestValidator(new FakeTimeProvider());

        validator.Validate(CreateValidPayRequest(cvv: cvv)).IsValid.Should().Be(expectedValid);
    }

    [Theory]
    [InlineData(" A ", "NP-12345", false)]
    [InlineData("   ", "NP-12345", false)]
    [InlineData(" NP ", "NP-12345", true)]
    [InlineData("Nova Poshta", " AB ", false)]
    [InlineData("Nova Poshta", "   ", false)]
    [InlineData("Nova Poshta", " ABC ", true)]
    [InlineData("Nova Poshta", "TRK-2026_001 99", true)]
    [InlineData("Nova Poshta", "TRK@123", false)]
    [InlineData("Nova Poshta", "TRK/123", false)]
    public void ShipInvoiceRequestValidator_ShouldValidateTrimmedLengthsAndTrackingRegex(
        string carrier,
        string trackingNumber,
        bool expectedValid)
    {
        var validator = new ShipInvoiceRequestValidator();

        validator.Validate(new ShipInvoiceRequest(carrier, trackingNumber)).IsValid.Should().Be(expectedValid);
    }

    [Fact]
    public void ShipInvoiceRequestValidator_ShouldEnforceMax100TrimmedLengths()
    {
        var validator = new ShipInvoiceRequestValidator();

        validator.Validate(new ShipInvoiceRequest($" {new string('C', 100)} ", $" {new string('T', 100)} "))
            .IsValid.Should().BeTrue();
        validator.Validate(new ShipInvoiceRequest(new string('C', 101), "TRK-12345"))
            .IsValid.Should().BeFalse();
        validator.Validate(new ShipInvoiceRequest("Nova Poshta", new string('T', 101)))
            .IsValid.Should().BeFalse();
    }

    [Fact]
    public void PaymentWebhookRequestValidator_ShouldValidateAllRequiredFieldsAndBounds()
    {
        var validator = new PaymentWebhookRequestValidator();

        validator.Validate(new PaymentWebhookRequest(Guid.NewGuid(), "tx-123", "Succeeded", "sig-abc"))
            .IsValid.Should().BeTrue();
        validator.Validate(new PaymentWebhookRequest(Guid.Empty, "tx-123", "Succeeded", "sig-abc"))
            .IsValid.Should().BeFalse();
        validator.Validate(new PaymentWebhookRequest(Guid.NewGuid(), "", "Succeeded", "sig-abc"))
            .IsValid.Should().BeFalse();
        validator.Validate(new PaymentWebhookRequest(Guid.NewGuid(), new string('x', 129), "Succeeded", "sig-abc"))
            .IsValid.Should().BeFalse();
        validator.Validate(new PaymentWebhookRequest(Guid.NewGuid(), "tx-123", "Succeeded", ""))
            .IsValid.Should().BeFalse();
        validator.Validate(new PaymentWebhookRequest(Guid.NewGuid(), "tx-123", "Succeeded", new string('s', 257)))
            .IsValid.Should().BeFalse();
    }

    [Theory]
    [InlineData("Succeeded", true)]
    [InlineData("paid", true)]
    [InlineData("FAILED", true)]
    [InlineData(" declined ", true)]
    [InlineData("Cancelled", true)]
    [InlineData("pending", false)]
    [InlineData("refunded", false)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    public void PaymentWebhookRequestValidator_ShouldValidateStatusValues(string status, bool expectedValid)
    {
        var validator = new PaymentWebhookRequestValidator();

        validator.Validate(new PaymentWebhookRequest(Guid.NewGuid(), "tx-123", status, "sig-abc"))
            .IsValid.Should().Be(expectedValid);
    }
}
