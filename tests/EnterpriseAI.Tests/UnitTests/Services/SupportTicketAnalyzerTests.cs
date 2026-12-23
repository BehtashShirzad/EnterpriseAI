using EnterpriseAI.Application.AI.Models.SupportTickets;
using EnterpriseAI.Infrastructure.AI;
using EnterpriseAI.Infrastructure.AI.Services;
using EnterpriseAI.Tests.Fakes;
using Microsoft.Extensions.AI;

namespace EnterpriseAI.Tests.UnitTests.Services;

public sealed class SupportTicketAnalyzerTests
{
    [Fact]
    public async Task Analyze_WhenProviderReturnsValidJson_ShouldReturnTypedAnalysis()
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

        var response = new ChatResponse(
            new ChatMessage(
                ChatRole.Assistant,
                json));

        using var fakeClient = new FakeChatClient(
            updates: [],
            response: response);

        var settings = new AiSettings();

        var analyzer = new SupportTicketAnalyzer(
            fakeClient,
            settings);

        const string text = """
            I purchased a laptop for 1200 EUR,
            but it arrived damaged.
            I would like a refund.
            """;

        // Act

        var result = await analyzer.AnalyzeAsync(text);

        // Assert

        Assert.NotNull(result);

        Assert.Equal(
            SupportTicketCategory.RefundRequest,
            result.Category);

        Assert.Equal(
            SupportTicketIssue.DamagedProduct,
            result.Issue);

        Assert.Equal("Laptop", result.Product);

        Assert.Equal(1200m, result.Amount);

        Assert.Equal("EUR", result.Currency);

        Assert.Equal(1, fakeClient.ResponseCallCount);

        Assert.Equal(0, fakeClient.StreamingCallCount);
    }


    [Theory]
    [InlineData(
        """{"category": "RefundRequest","issue": "DamagedProduct","summary": "Customer requests a refund.","product": "Laptop","amount": 1200,"currency": "EUR","extra22":"ABCD"}"""
        )]
    [InlineData("{")]
    [InlineData("""{"Category":}""")]
    public async Task Analyze_WhenProviderReturnsInvalidJson_ShouldThrow(string json)
    {
        // Arrange
 

        var response = new ChatResponse(
            new ChatMessage(
                ChatRole.Assistant,
                json));

        using var fakeClient = new FakeChatClient(
            updates: [],
            response: response);

        var settings = new AiSettings();

        var analyzer = new SupportTicketAnalyzer(
            fakeClient,
            settings);

        

        // Act

        // Assert
        await Assert.ThrowsAnyAsync<InvalidOperationException>(
               () => analyzer.AnalyzeAsync(
                   "My laptop is damaged."));
    }


    [Fact]
    public async Task Analyze_WhenProviderReturnsEmptyResponse_ShouldThrow()
    {
        // Arrange

        const string json = "";

        var response = new ChatResponse(
            new ChatMessage(
                ChatRole.Assistant,
                json));

        using var fakeClient = new FakeChatClient(
            updates: [],
            response: response);

        var settings = new AiSettings();

        var analyzer = new SupportTicketAnalyzer(
            fakeClient,
            settings);

        

        // Act

        // Assert
        await Assert.ThrowsAnyAsync<InvalidOperationException>(
                   () => analyzer.AnalyzeAsync(
                       "My laptop is damaged." ));
    }


    [Fact]
    public async Task Analyze_WhenInputIsEmpty_ShouldThrow()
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

        var response = new ChatResponse(
            new ChatMessage(
                ChatRole.Assistant,
                json));

        using var fakeClient = new FakeChatClient(
            updates: [],
            response: response);

        var settings = new AiSettings();

        var analyzer = new SupportTicketAnalyzer(
            fakeClient,
            settings);
         

        // Act

         

        // Assert


        await Assert.ThrowsAnyAsync<ArgumentException>(
            () => analyzer.AnalyzeAsync(
                ""));

    }
    [Fact]
    public async Task Analyze_WhenCancelled_ShouldThrow()
    {
        // Arrange

        using var fakeClient = new FakeChatClient(
            updates: []);

        var analyzer = new SupportTicketAnalyzer(
            fakeClient,
            new AiSettings());

        using var cts = new CancellationTokenSource();

        cts.Cancel();

        // Act & Assert

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => analyzer.AnalyzeAsync(
                "My laptop is damaged.",
                cts.Token));

        Assert.Equal(0, fakeClient.ResponseCallCount);
    }
}