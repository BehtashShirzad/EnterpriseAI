using EnterpriseAI.Application.AI.Models.SupportTickets;
using EnterpriseAI.Application.AI.Validation;

namespace EnterpriseAI.Tests.UnitTests.Validation;

public sealed class SupportTicketAnalysisValidatorTests
{
    [Fact]
    public void Validate_WhenAnalysisIsValid_ShouldReturnNoErrors()
    {
        // Arrange

        var analysis = CreateValidAnalysis();

        // Act

        var errors =
            SupportTicketAnalysisValidator.Validate(analysis);

        // Assert

        Assert.Empty(errors);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_WhenSummaryIsInvalid_ShouldReturnError(
        string? summary)
    {
        // Arrange

        var analysis = CreateValidAnalysis() with
        {
            Summary = summary!
        };

        // Act

        var errors =
            SupportTicketAnalysisValidator.Validate(analysis);

        // Assert

        Assert.Equal(
            "SUMMARY_REQUIRED",
            Assert.Single(errors));
    }

    [Fact]
    public void Validate_WhenAmountIsNegative_ShouldReturnError()
    {
        // Arrange

        var analysis = CreateValidAnalysis() with
        {
            Amount = -1200m
        };

        // Act

        var errors =
            SupportTicketAnalysisValidator.Validate(analysis);

        // Assert

        Assert.Equal(
            "INVALID_AMOUNT",
            Assert.Single(errors));
    }

    [Theory]
    [InlineData("")]
    [InlineData("EU")]
    [InlineData("EURO")]
    [InlineData("eur")]
    [InlineData("E1R")]
    public void Validate_WhenCurrencyIsInvalid_ShouldReturnError(
        string currency)
    {
        // Arrange

        var analysis = CreateValidAnalysis() with
        {
            Currency = currency
        };

        // Act

        var errors =
            SupportTicketAnalysisValidator.Validate(analysis);

        // Assert

        Assert.Equal(
            "INVALID_CURRENCY",
            Assert.Single(errors));
    }

    [Fact]
    public void Validate_WhenCategoryIsInvalid_ShouldReturnError()
    {
        // Arrange

        var analysis = CreateValidAnalysis() with
        {
            Category = (SupportTicketCategory)999
        };

        // Act

        var errors =
            SupportTicketAnalysisValidator.Validate(analysis);

        // Assert

        Assert.Equal(
            "INVALID_CATEGORY",
            Assert.Single(errors));
    }

    [Fact]
    public void Validate_WhenIssueIsInvalid_ShouldReturnError()
    {
        // Arrange

        var analysis = CreateValidAnalysis() with
        {
            Issue = (SupportTicketIssue)999
        };

        // Act

        var errors =
            SupportTicketAnalysisValidator.Validate(analysis);

        // Assert

        Assert.Equal(
            "INVALID_ISSUE",
            Assert.Single(errors));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_WhenProductIsEmpty_ShouldReturnError(
        string product)
    {
        // Arrange

        var analysis = CreateValidAnalysis() with
        {
            Product = product
        };

        // Act

        var errors =
            SupportTicketAnalysisValidator.Validate(analysis);

        // Assert

        Assert.Equal(
            "INVALID_PRODUCT",
            Assert.Single(errors));
    }

    [Fact]
    public void Validate_WhenNullableFieldsAreNull_ShouldReturnNoErrors()
    {
        // Arrange

        var analysis = CreateValidAnalysis() with
        {
            Product = null,
            Amount = null,
            Currency = null
        };

        // Act

        var errors =
            SupportTicketAnalysisValidator.Validate(analysis);

        // Assert

        Assert.Empty(errors);
    }

    [Fact]
    public void Validate_WhenMultipleFieldsAreInvalid_ShouldReturnAllErrors()
    {
        // Arrange

        var analysis = CreateValidAnalysis() with
        {
            Category = (SupportTicketCategory)999,
            Issue = (SupportTicketIssue)999,
            Summary = "",
            Product = "   ",
            Amount = -1200m,
            Currency = "INVALID"
        };

        // Act

        var errors =
            SupportTicketAnalysisValidator.Validate(analysis);

        // Assert

        Assert.Equal(6, errors.Count);

        Assert.Contains("INVALID_CATEGORY", errors);
        Assert.Contains("INVALID_ISSUE", errors);
        Assert.Contains("SUMMARY_REQUIRED", errors);
        Assert.Contains("INVALID_PRODUCT", errors);
        Assert.Contains("INVALID_AMOUNT", errors);
        Assert.Contains("INVALID_CURRENCY", errors);
    }

    [Fact]
    public void Validate_WhenCategoryAndIssueAreUnknown_ShouldReturnNoErrors()
    {
        // Arrange

        var analysis = CreateValidAnalysis() with
        {
            Category = SupportTicketCategory.Unknown,
            Issue = SupportTicketIssue.Unknown
        };

        // Act

        var errors =
            SupportTicketAnalysisValidator.Validate(analysis);

        // Assert

        Assert.Empty(errors);
    }

    private static SupportTicketAnalysis CreateValidAnalysis()
    {
        return new SupportTicketAnalysis(
            Category: SupportTicketCategory.RefundRequest,
            Issue: SupportTicketIssue.DamagedProduct,
            Summary: "Customer requests a refund.",
            Product: "Laptop",
            Amount: 1200m,
            Currency: "EUR");
    }
}