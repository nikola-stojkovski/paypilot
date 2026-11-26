using Microsoft.Extensions.AI;
using PayPilot.Infrastructure.Ai.Pipeline;

namespace PayPilot.Infrastructure.Ai.Tests;

public class ChatPipelineTests
{
    // A tool that returns personal data, like a contact or bank-details tool would
    private static readonly AIFunction GetContact = AIFunctionFactory.Create(
        () => new { Email = "ana.petrovska@example.com", Iban = "MK07250120000058984" },
        name: "GetContact");

    private static (IChatClient Pipeline, ScriptedChatClient Model) Build(params ChatResponse[] script)
    {
        var model = new ScriptedChatClient(script);
        var pipeline = model.AsBuilder().UsePayPilotPipeline(recordMessagesInTraces: false).Build();
        return (pipeline, model);
    }

    private static ChatResponse CallsTool(string name) =>
        new(new ChatMessage(ChatRole.Assistant, [new FunctionCallContent("call-1", name)]));

    private static ChatResponse Answers(string text) =>
        new(new ChatMessage(ChatRole.Assistant, text));

    [Fact]
    public async Task Tool_results_reach_the_model_redacted()
    {
        var (pipeline, model) = Build(CallsTool("GetContact"), Answers("Done."));

        await pipeline.GetResponseAsync(
            [new ChatMessage(ChatRole.User, "Where does my salary go?")],
            new ChatOptions { Tools = [GetContact] });

        Assert.Equal(2, model.Requests.Count);
        var toolResult = model.Requests[1].Messages.SelectMany(m => m.Contents).OfType<FunctionResultContent>().Single();
        var text = Assert.IsType<string>(toolResult.Result);
        Assert.False(PiiRedactor.ContainsPii(text));
        Assert.Contains("[IBAN]", text);
    }

    [Fact]
    public async Task User_text_reaches_the_model_redacted()
    {
        var (pipeline, model) = Build(Answers("Hello."));

        await pipeline.GetResponseAsync([new ChatMessage(ChatRole.User, "I'm Ana, ana.petrovska@example.com.")]);

        Assert.False(PiiRedactor.ContainsPii(Assert.Single(model.Requests).Messages.Single().Text));
    }

    [Fact]
    public async Task Temperature_defaults_to_zero()
    {
        var (pipeline, model) = Build(Answers("Hello."));

        await pipeline.GetResponseAsync([new ChatMessage(ChatRole.User, "Hi")]);

        Assert.Equal(0f, Assert.Single(model.Requests).Options?.Temperature);
    }
}