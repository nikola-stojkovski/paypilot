using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.AI;
using PayPilot.Infrastructure.Ai.Prompts;
using PayPilot.Infrastructure.Ai.Tools;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace PayPilot.Api.Controllers;

[ApiController]
[Route("chat")]
public class ChatController : ControllerBase
{
    private static readonly string SystemPrompt = PromptLibrary.Get("chat-system");

    private readonly IChatClient _chatClient;
    private readonly PayrollTools _payrollTools;
    private readonly TimeProvider _timeProvider;

    public ChatController(IChatClient chatClient, PayrollTools payrollTools, TimeProvider timeProvider)
    {
        _chatClient = chatClient;
        _payrollTools = payrollTools;
        _timeProvider = timeProvider;
    }

    [HttpPost]
    public IResult Post(ChatRequest request, CancellationToken ct)
        => TypedResults.ServerSentEvents(StreamAsync(request.Message, ct));

    private async IAsyncEnumerable<ChatChunk> StreamAsync(string message, [EnumeratorCancellation] CancellationToken ct)
    {
        // The model has no clock: "November" and "last month" need today's date
        var today = DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime)
            .ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        List<ChatMessage> messages =
        [
            new(ChatRole.System, $"{SystemPrompt}\n\nToday is {today}."),
            new(ChatRole.User, message)
        ];

        var options = new ChatOptions { Tools = _payrollTools.AsAITools() };

        // Tool calls and tool results also stream through here, but carry no text: only the answer reaches the browser
        await foreach (var update in _chatClient.GetStreamingResponseAsync(messages, options, ct))
        {
            if (!string.IsNullOrEmpty(update.Text))
                yield return new ChatChunk(update.Text);
        }
    }
}

public record ChatRequest(string Message);
public record ChatChunk(string Text);