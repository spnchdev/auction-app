using Catalog.Application.Validators;
using Catalog.Contracts;
using FluentAssertions;

namespace AuctionPlatform.UnitTests.Catalog;

public sealed class LotQueryParametersValidatorTests
{
    private static LotQueryParameters CreateValidQuery(
        string? search = null,
        Guid? categoryId = null,
        string? status = null,
        decimal? minPrice = null,
        decimal? maxPrice = null,
        string? sortBy = null,
        int page = 1,
        int pageSize = 12)
    {
        return new LotQueryParameters(search, categoryId, status, minPrice, maxPrice, sortBy, page, pageSize);
    }

    [Fact]
    public void Validate_DefaultQuery_ShouldPass()
    {
        var validator = new LotQueryParametersValidator();

        validator.Validate(CreateValidQuery()).IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_Search_ShouldEnforceMaxLength200()
    {
        var validator = new LotQueryParametersValidator();

        validator.Validate(CreateValidQuery(search: new string('a', 200))).IsValid.Should().BeTrue();
        validator.Validate(CreateValidQuery(search: new string('a', 201))).IsValid.Should().BeFalse();
    }

    [Fact]
    public void Validate_CategoryId_ShouldRejectEmptyGuid()
    {
        var validator = new LotQueryParametersValidator();

        validator.Validate(CreateValidQuery(categoryId: Guid.NewGuid())).IsValid.Should().BeTrue();
        validator.Validate(CreateValidQuery(categoryId: Guid.Empty)).IsValid.Should().BeFalse();
    }

    [Theory]
    [InlineData(0.0, null, true)]
    [InlineData(1_000_000_000.0, null, true)]
    [InlineData(-0.01, null, false)]
    [InlineData(1_000_000_000.01, null, false)]
    [InlineData(null, 0.0, true)]
    [InlineData(null, 1_000_000_000.0, true)]
    [InlineData(null, -1.0, false)]
    [InlineData(null, 1_000_000_000.01, false)]
    [InlineData(100.0, 100.0, true)]
    [InlineData(100.0, 200.0, true)]
    [InlineData(100.0, 99.99, false)]
    public void Validate_PriceBounds_ShouldEnforceRangeAndOrdering(
        double? minPrice,
        double? maxPrice,
        bool expectedValid)
    {
        var validator = new LotQueryParametersValidator();
        var query = CreateValidQuery(
            minPrice: minPrice.HasValue ? Convert.ToDecimal(minPrice.Value) : null,
            maxPrice: maxPrice.HasValue ? Convert.ToDecimal(maxPrice.Value) : null);

        validator.Validate(query).IsValid.Should().Be(expectedValid);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("   ", true)]
    [InlineData("Active", true)]
    [InlineData("scheduled", true)]
    [InlineData("Active, Scheduled, Ended", true)]
    [InlineData("Sold,Unsold,Cancelled", true)]
    [InlineData("Bogus", false)]
    [InlineData("Active,Bogus", false)]
    [InlineData("1", false)]
    [InlineData("0", false)]
    [InlineData("Active, 2", false)]
    public void Validate_Status_ShouldRejectBogusAndNumericValues(string? status, bool expectedValid)
    {
        var validator = new LotQueryParametersValidator();
        var query = CreateValidQuery(status: status);

        validator.Validate(query).IsValid.Should().Be(expectedValid);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("   ", true)]
    [InlineData("popularity", true)]
    [InlineData("priceAsc", true)]
    [InlineData("priceDesc", true)]
    [InlineData("endingSoon", true)]
    [InlineData("newest", true)]
    [InlineData(" PRICEASC ", true)]
    [InlineData("invalid", false)]
    [InlineData("createdAt", false)]
    public void Validate_SortBy_ShouldAllowOnlySupportedOptions(string? sortBy, bool expectedValid)
    {
        var validator = new LotQueryParametersValidator();
        var query = CreateValidQuery(sortBy: sortBy);

        validator.Validate(query).IsValid.Should().Be(expectedValid);
    }

    [Theory]
    [InlineData(1, 1, true)]
    [InlineData(1, 50, true)]
    [InlineData(0, 12, false)]
    [InlineData(-1, 12, false)]
    [InlineData(1, 0, false)]
    [InlineData(1, 51, false)]
    public void Validate_Pagination_ShouldEnforcePageAndPageSizeBounds(int page, int pageSize, bool expectedValid)
    {
        var validator = new LotQueryParametersValidator();
        var query = CreateValidQuery(page: page, pageSize: pageSize);

        validator.Validate(query).IsValid.Should().Be(expectedValid);
    }
}
