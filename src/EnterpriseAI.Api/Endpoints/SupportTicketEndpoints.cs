using EnterpriseAI.Application.AI.Exceptions;
using EnterpriseAI.Application.AI.Interfaces;
using EnterpriseAI.Application.AI.Models.SupportTickets;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EnterpriseAI.Api.Endpoints;

public static class SupportTicketEndpoints
{
    private const int MaxTextLength = 10_000;

    private static readonly JsonSerializerOptions
        ResponseJsonOptions = new(JsonSerializerDefaults.Web)
        {
            Converters =
            {
                new JsonStringEnumConverter(
                    namingPolicy: null,
                    allowIntegerValues: false)
            }
        };

    public static IEndpointRouteBuilder MapSupportTicketEndpoints(
        this IEndpointRouteBuilder app)
    {
        var group = app
            .MapGroup("/api/support-tickets")
            .WithTags("Support Tickets");

        group.MapPost("/analyze", AnalyzeAsync);

        return app;
    }

    private static async Task<IResult> AnalyzeAsync(
        SupportTicketAnalysisRequest request,
        ISupportTicketAnalyzer analyzer,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Text)
            || request.Text.Length > MaxTextLength)
        {
            return Results.BadRequest(new
            {
                Error = "Invalid text length.",
                Code = "INVALID_INPUT"
            });
        }

        var logger = loggerFactory.CreateLogger(
            nameof(SupportTicketEndpoints));

        try
        {
            var result = await analyzer.AnalyzeAsync(
                request.Text,
                cancellationToken);

            return Results.Json(
                result,
                ResponseJsonOptions);
        }
        catch (InvalidStructuredOutputException)
        {
            logger.LogWarning(
                "AI provider returned invalid structured output.");

            return Results.Problem(
                statusCode: StatusCodes.Status502BadGateway,
                title: "Invalid AI response.",
                extensions: new Dictionary<string, object?>
                {
                    ["code"] = "INVALID_STRUCTURED_OUTPUT"
                });
        }
        catch (StructuredOutputValidationException ex)
        {
            logger.LogWarning(
                "Structured output validation failed: {ErrorCodes}",
                string.Join(", ", ex.Errors));

            return Results.Problem(
                statusCode: StatusCodes.Status502BadGateway,
                title: "AI response failed business validation.",
                extensions: new Dictionary<string, object?>
                {
                    ["code"] = "STRUCTURED_OUTPUT_VALIDATION_FAILED"
                });
        }
        catch (AiProviderException)
        {
            logger.LogError(
                "Communication with the AI provider failed.");

            return Results.Problem(
                statusCode: StatusCodes.Status502BadGateway,
                title: "AI provider is unavailable.",
                extensions: new Dictionary<string, object?>
                {
                    ["code"] = "AI_PROVIDER_FAILURE"
                });
        }
    }
}