using EnterpriseAI.Infrastructure.AI.Tools.BuiltIn;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace EnterpriseAI.Infrastructure.AI.Tools.Security;

public sealed class ToolExecutionPolicy(ILogger<ToolExecutionPolicy> logger)
{
    readonly ILogger<ToolExecutionPolicy> _logger = logger;
    private const int MaximumToolsPerIteration = 2;

    private static readonly TimeSpan ToolExecutionTimeout =
        TimeSpan.FromSeconds(5);

    private static readonly HashSet<string> AllowedToolNames =
        new(StringComparer.Ordinal)
        {
            SystemTimeToolDefinition.Name,
            CalculatorToolDefinition.Name
        };

    public static bool IsAllowed(string toolName)
    {
        return AllowedToolNames.Contains(toolName);
    }

    public async ValueTask<object?> InvokeAsync(
     FunctionInvocationContext context,
     CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();

        var outcome = "Failed";

        var toolName = IsAllowed(context.Function.Name)
            ? context.Function.Name
            : "UnapprovedTool";

        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!IsAllowed(context.Function.Name))
            {
                outcome = "Denied";

                throw new UnauthorizedAccessException(
                    "Tool execution is not permitted.");
            }

            outcome = "LimitExceeded";

            ValidateExecutionLimits(context);

            outcome = "InvalidArguments";

            ToolArgumentValidator.Validate(
                context.Function.Name,
                context.Arguments);

            outcome = "Failed";

            using var timeoutCts =
                new CancellationTokenSource(ToolExecutionTimeout);

            using var linkedCts =
                CancellationTokenSource.CreateLinkedTokenSource(
                    cancellationToken,
                    timeoutCts.Token);

            try
            {
                var result = await context.Function.InvokeAsync(
                    context.Arguments,
                    linkedCts.Token);

                cancellationToken.ThrowIfCancellationRequested();

                timeoutCts.Token.ThrowIfCancellationRequested();

                outcome = "Succeeded";

                return result;
            }
            catch (OperationCanceledException ex)
                when (!cancellationToken.IsCancellationRequested
                      && timeoutCts.IsCancellationRequested)
            {
                throw new TimeoutException(
                    "Tool execution exceeded the allowed duration.",
                    ex);
            }
        }
        catch (TimeoutException)
        {
            outcome = "TimedOut";
            throw;
        }
        catch (OperationCanceledException)
        {
            outcome = "Cancelled";
            throw;
        }
        finally
        {
            stopwatch.Stop();

            var logLevel = outcome switch
            {
                "Succeeded" => LogLevel.Information,
                "Cancelled" => LogLevel.Information,
                "Failed" => LogLevel.Error,
                _ => LogLevel.Warning
            };

            logger.Log(logLevel,new EventId(5100, "AiToolExecution"),
                """
            AI tool execution: Tool={ToolName},\
            Outcome={Outcome}, \
            DurationMs={DurationMs}, \
            Iteration={Iteration}, \
            FunctionCount={FunctionCount}, \
            IsStreaming={IsStreaming}, \
            TraceId={TraceId}
            """,
                toolName,
                outcome,
                stopwatch.Elapsed.TotalMilliseconds,
                context.Iteration,
                context.FunctionCount,
                context.IsStreaming,
                Activity.Current?.TraceId.ToString());
        }
    }

    private static void ValidateExecutionLimits(
    FunctionInvocationContext context)
    {
        if (context.FunctionCount > MaximumToolsPerIteration)
        {
            throw new InvalidOperationException(
                "Maximum tool calls per iteration exceeded.");
        }
    }
}