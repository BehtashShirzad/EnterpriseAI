using EnterpriseAI.Application.AI.Models.SupportTickets;
using EnterpriseAI.Tests.Fakes;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace EnterpriseAI.Tests.Integration;

public sealed class SupportTicketEndpointTests
{
    [Fact]
    public async Task Analyze_WhenSuccessful_ShouldReturnOk()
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

        var chatResponse = new ChatResponse(
            new ChatMessage(
                ChatRole.Assistant,
                json));

        await using var factory =
            new EnterpriseAiApiFactory(
                updates: [],
                response: chatResponse);

        using var client = factory.CreateClient();

        var request = new SupportTicketAnalysisRequest(
            "My laptop arrived damaged. I want a refund.");

        // Act

        using var response = await client.PostAsJsonAsync(
            "/api/support-tickets/analyze",
            request);

        // Assert

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        Assert.Equal(
            "application/json",
            response.Content.Headers.ContentType?.MediaType);

        var result = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            "RefundRequest",
            result.GetProperty("category").GetString());

        Assert.Equal(
            "DamagedProduct",
            result.GetProperty("issue").GetString());

        Assert.Equal(
            "Customer requests a refund.",
            result.GetProperty("summary").GetString());

        Assert.Equal(
            "Laptop",
            result.GetProperty("product").GetString());

        Assert.Equal(
            1200m,
            result.GetProperty("amount").GetDecimal());

        Assert.Equal(
            "EUR",
            result.GetProperty("currency").GetString());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task Analyze_WhenInputIsEmpty_ShouldReturnBadRequest(
    string? text)
    {
        // Arrange

        await using var factory =
            new EnterpriseAiApiFactory([]);

        using var client = factory.CreateClient();

        var request = new SupportTicketAnalysisRequest(text);

        // Act

        using var response = await client.PostAsJsonAsync(
            "/api/support-tickets/analyze",
            request);

        // Assert

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            "INVALID_INPUT",
            result.GetProperty("code").GetString());

        Assert.Equal(
            0,
            GetFakeClient(factory).ResponseCallCount);
    }

    [Fact]
    public async Task Analyze_WhenInputIsTooLong_ShouldReturnBadRequest()
    {
        // Arrange

        await using var factory =
            new EnterpriseAiApiFactory([]);

        using var client = factory.CreateClient();

        var request = new SupportTicketAnalysisRequest(
            new string('x', 10_001));

        // Act

        using var response = await client.PostAsJsonAsync(
            "/api/support-tickets/analyze",
            request);

        // Assert

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            "INVALID_INPUT",
            result.GetProperty("code").GetString());

        Assert.Equal(
            0,
            GetFakeClient(factory).ResponseCallCount);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{")]
    [InlineData("{}")]
    public async Task Analyze_WhenStructuredOutputIsInvalid_ShouldReturnBadGateway(
    string json)
    {
        // Arrange

        var chatResponse = CreateChatResponse(json);

        await using var factory =
            new EnterpriseAiApiFactory(
                updates: [],
                response: chatResponse);

        using var client = factory.CreateClient();

        // Act

        using var response = await client.PostAsJsonAsync(
            "/api/support-tickets/analyze",
            new SupportTicketAnalysisRequest(
                "My laptop arrived damaged."));

        // Assert

        await AssertProblemAsync(
            response,
            HttpStatusCode.BadGateway,
            "INVALID_STRUCTURED_OUTPUT");

        Assert.Equal(
            1,
            GetFakeClient(factory).ResponseCallCount);
    }

    [Fact]
    public async Task Analyze_WhenBusinessValidationFails_ShouldReturnBadGateway()
    {
        // Arrange

        const string json = """
    {
      "category": "RefundRequest",
      "issue": "DamagedProduct",
      "summary": "Customer requests a refund.",
      "product": "Laptop",
      "amount": -1200,
      "currency": "EUR"
    }
    """;

        await using var factory =
            new EnterpriseAiApiFactory(
                updates: [],
                response: CreateChatResponse(json));

        using var client = factory.CreateClient();

        // Act

        using var response = await client.PostAsJsonAsync(
            "/api/support-tickets/analyze",
            new SupportTicketAnalysisRequest(
                "My laptop arrived damaged."));

        // Assert

        await AssertProblemAsync(
            response,
            HttpStatusCode.BadGateway,
            "STRUCTURED_OUTPUT_VALIDATION_FAILED");

        Assert.Equal(
            1,
            GetFakeClient(factory).ResponseCallCount);
    }

    [Fact]
    public async Task Analyze_WhenProviderFails_ShouldReturnBadGateway()
    {
        // Arrange

        var providerException =
            new HttpRequestException(
                "Simulated AI provider communication failure.");

        await using var factory =
            new EnterpriseAiApiFactory(
                updates: [],
                responseException: providerException);

        using var client = factory.CreateClient();

        // Act

        using var response = await client.PostAsJsonAsync(
            "/api/support-tickets/analyze",
            new SupportTicketAnalysisRequest(
                "My laptop arrived damaged."));

        // Assert

        await AssertProblemAsync(
            response,
            HttpStatusCode.BadGateway,
            "AI_PROVIDER_FAILURE");

        Assert.Equal(
            1,
            GetFakeClient(factory).ResponseCallCount);
    }

    [Fact]
    public async Task Analyze_WhenNullableInformationIsMissing_ShouldReturnOk()
    {
        // Arrange

        const string json = """
    {
      "category": "TechnicalSupport",
      "issue": "SoftwareProblem",
      "summary": "Customer reports a software problem.",
      "product": null,
      "amount": null,
      "currency": null
    }
    """;

        await using var factory =
            new EnterpriseAiApiFactory(
                updates: [],
                response: CreateChatResponse(json));

        using var client = factory.CreateClient();

        // Act

        using var response = await client.PostAsJsonAsync(
            "/api/support-tickets/analyze",
            new SupportTicketAnalysisRequest(
                "The application is not working."));

        // Assert

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            "TechnicalSupport",
            result.GetProperty("category").GetString());

        Assert.Equal(
            "SoftwareProblem",
            result.GetProperty("issue").GetString());

        Assert.Equal(
            JsonValueKind.Null,
            result.GetProperty("product").ValueKind);

        Assert.Equal(
            JsonValueKind.Null,
            result.GetProperty("amount").ValueKind);

        Assert.Equal(
            JsonValueKind.Null,
            result.GetProperty("currency").ValueKind);

        Assert.Equal(
            1,
            GetFakeClient(factory).ResponseCallCount);
    }

    [Fact]
    public async Task Analyze_WhenProviderFails_ShouldNotExposeInternalDetails()
    {
        // Arrange

        const string internalError =
            "Internal provider diagnostic marker ABC123";

        var providerException =
            new HttpRequestException(internalError);

        await using var factory =
            new EnterpriseAiApiFactory(
                updates: [],
                responseException: providerException);

        using var client = factory.CreateClient();

        // Act

        using var response = await client.PostAsJsonAsync(
            "/api/support-tickets/analyze",
            new SupportTicketAnalysisRequest(
                "My laptop arrived damaged."));

        // Assert

        await AssertProblemAsync(
            response,
            HttpStatusCode.BadGateway,
            "AI_PROVIDER_FAILURE");

        var body = await response.Content.ReadAsStringAsync();

        Assert.DoesNotContain(internalError, body);
        Assert.DoesNotContain("ABC123", body);
        Assert.DoesNotContain("HttpRequestException", body);
        Assert.DoesNotContain("StackTrace", body);
    }

    private static ChatResponse CreateChatResponse(string json)
    {
        return new ChatResponse(
            new ChatMessage(
                ChatRole.Assistant,
                json));
    }

    private static FakeChatClient GetFakeClient(
    EnterpriseAiApiFactory factory)
    {
        var chatClient =
            factory.Services.GetRequiredService<IChatClient>();

        return Assert.IsType<FakeChatClient>(chatClient);
    }

    private static async Task AssertProblemAsync(
    HttpResponseMessage response,
    HttpStatusCode expectedStatus,
    string expectedCode)
    {
        Assert.Equal(
            expectedStatus,
            response.StatusCode);

        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            (int)expectedStatus,
            problem.GetProperty("status").GetInt32());

        Assert.Equal(
            expectedCode,
            problem.GetProperty("code").GetString());

        Assert.False(
            string.IsNullOrWhiteSpace(
                problem.GetProperty("title").GetString()));
    }
}