using EnterpriseAI.Application.AI.Models.SupportTickets;
using EnterpriseAI.Infrastructure.AI.Serialization;
using System.Text.Json;

namespace EnterpriseAI.Tests.Serialization;

public sealed class SupportTicketJsonTests
{
    [Fact]
    public void Deserialize_WhenJsonIsValid_ShouldReturnTypedAnalysis()
    {
        // Arrange

        const string json = """
        {
          "category": "RefundRequest",
          "issue": "DamagedProduct",
          "summary": "Customer requests a refund.",
          "product": "Laptop",
          "amount": 1200,
          "currency": "EUR"
        }
        """;

        var options = SupportTicketJson.CreateOptions();

        // Act

        var result =
            JsonSerializer.Deserialize<SupportTicketAnalysis>(
                json,
                options);

        // Assert

        Assert.NotNull(result);

        Assert.Equal(
            SupportTicketCategory.RefundRequest,
            result.Category);

        Assert.Equal(
            SupportTicketIssue.DamagedProduct,
            result.Issue);

        Assert.Equal(
            "Customer requests a refund.",
            result.Summary);

        Assert.Equal("Laptop", result.Product);
        Assert.Equal(1200m, result.Amount);
        Assert.Equal("EUR", result.Currency);
    }


    [Fact]
    public void Deserialize_WhenNullableFieldsAreNull_ShouldSucceed()
    {
        // Arrange

        const string json = """
        {
          "category": "RefundRequest",
          "issue": "DamagedProduct",
          "summary": "Customer requests a refund.",
          "product": null,
          "amount": null,
          "currency": null
        }
        """;

        var options = SupportTicketJson.CreateOptions();

        // Act

        var result =
            JsonSerializer.Deserialize<SupportTicketAnalysis>(
                json,
                options);

        // Assert

        Assert.NotNull(result);

        Assert.Equal(
            SupportTicketCategory.RefundRequest,
            result.Category);

        Assert.Equal(
            SupportTicketIssue.DamagedProduct,
            result.Issue);

        Assert.Equal(
            "Customer requests a refund.",
            result.Summary);

        Assert.Null(result.Amount);
        Assert.Null(result.Product);
        Assert.Null(result.Currency);
     
    }

    [Fact]
    public void Deserialize_WhenEnumIsInvalid_ShouldThrow()
    {
        // Arrange

        const string json = """
        {
          "category": "invalidEnummmmmmm",
          "issue": "DamagedProduct",
          "summary": "Customer requests a refund.",
          "product": null,
          "amount": null,
          "currency": null
        }
        """;

        var options = SupportTicketJson.CreateOptions();

        // Act

      

        // Assert

        Assert.Throws<JsonException>(() =>
    JsonSerializer.Deserialize<SupportTicketAnalysis>(
        json,
        options));

    }


    [Fact]
    public void Deserialize_WhenEnumIsNumeric_ShouldThrow()
    {
        // Arrange

        const string json = """
        {
          "category": "1",
          "issue": "2",
          "summary": "Customer requests a refund.",
          "product": null,
          "amount": null,
          "currency": null
        }
        """;

        var options = SupportTicketJson.CreateOptions();

        // Act

      

        // Assert

        Assert.Throws<JsonException>(() =>
    JsonSerializer.Deserialize<SupportTicketAnalysis>(
        json,
        options));

    }


    [Fact]
    public void Deserialize_WhenRequiredFieldIsMissing_ShouldThrow()
    {
        // Arrange

        const string json = """
        {
          
          "summary": "Customer requests a refund.",
          "product": null,
          "amount": null,
          "currency": null
        }
        """;

        var options = SupportTicketJson.CreateOptions();

        // Act

       

        // Assert

        Assert.Throws<JsonException>(() =>
    JsonSerializer.Deserialize<SupportTicketAnalysis>(
        json,
        options));

    }


    [Fact]
    public void Deserialize_WhenUnknownFieldExists_ShouldThrow()
    {
        // Arrange

        const string json = """
        {
          
          "summary": "Customer requests a refund.",
          "product": null,
          "amount": null,
          "currency": null,
          "extrafield":"inject ABCD"
        }
        """;

        var options = SupportTicketJson.CreateOptions();

        // Act

       

        // Assert

        Assert.Throws<JsonException>(() =>
    JsonSerializer.Deserialize<SupportTicketAnalysis>(
        json,
        options));

    }
}