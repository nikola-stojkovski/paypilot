using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using System.Diagnostics;
using System.Text.Json;

namespace PayPilot.Infrastructure.Ai.Pipeline;

public static class ChatPipeline
{
    /// <summary>
    /// PayPilot's chat pipeline. Order matters: the first layer is the outermost.
    /// Defaults → tool loop → redaction (sees every model call, tool results included)
    /// → telemetry (records only what the model receives, already redacted).
    /// </summary>
    public static ChatClientBuilder UsePayPilotPipeline(this ChatClientBuilder builder, bool recordMessagesInTraces) =>
        builder
            .ConfigureOptions(options => options.Temperature ??= 0f)
            .UseLoggedFunctionInvocation(maximumIterations: 4)
            .UsePiiRedaction()
            .UseOpenTelemetry(configure: telemetry => telemetry.EnableSensitiveData = recordMessagesInTraces);

    /// <summary>
    /// The tool loop with a low round limit (the default 40 rounds would take minutes on CPU)
    /// and a log line for every tool call.
    /// </summary>
    public static ChatClientBuilder UseLoggedFunctionInvocation(this ChatClientBuilder builder, int maximumIterations) =>
        builder.Use((innerClient, services) =>
        {
            var loggerFactory = services.GetService<ILoggerFactory>() ?? NullLoggerFactory.Instance;
            var logger = loggerFactory.CreateLogger("PayPilot.Tools");

            return new FunctionInvokingChatClient(innerClient, loggerFactory, services)
            {
                MaximumIterationsPerRequest = maximumIterations,

                FunctionInvoker = async (context, cancellationToken) =>
                {
                    // Arguments are logged: dates and amounts the model chose, untrusted input worth seeing.
                    // Results are logged by size only: they contain pay data.
                    var arguments = JsonSerializer.Serialize(
                        context.Arguments.ToDictionary(pair => pair.Key, pair => pair.Value),
                        AIJsonUtilities.DefaultOptions);
                    var stopwatch = Stopwatch.StartNew();

                    try
                    {
                        var result = await context.Function.InvokeAsync(context.Arguments, cancellationToken);
                        var size = JsonSerializer.Serialize(result, AIJsonUtilities.DefaultOptions).Length;

                        logger.LogInformation(
                            "Tool {Tool}({Arguments}) returned {Size} chars in {Elapsed} ms",
                            context.Function.Name,
                            arguments,
                            size,
                            stopwatch.ElapsedMilliseconds);

                        return result;
                    }
                    catch (Exception exception)
                    {
                        logger.LogWarning(
                            exception,
                            "Tool {Tool}({Arguments}) failed after {Elapsed} ms",
                            context.Function.Name,
                            arguments,
                            stopwatch.ElapsedMilliseconds);
                        throw;
                    }
                },
            };
        });

    public static ChatClientBuilder UsePiiRedaction(this ChatClientBuilder builder) =>
        builder.Use((innerClient, services) =>
            new PiiRedactingChatClient(
                innerClient,
                services.GetService<ILogger<PiiRedactingChatClient>>() ?? NullLogger<PiiRedactingChatClient>.Instance));
}