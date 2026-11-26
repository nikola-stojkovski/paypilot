using Microsoft.Extensions.AI;
using PayPilot.Infrastructure.Ai.Tools;

namespace PayPilot.Infrastructure.Ai.Tests;

public class PayrollToolsTests
{
    private static List<AIFunction> ToolsFor(StubPayrollService stub) =>
        new PayrollTools(stub).AsAITools().OfType<AIFunction>().ToList();

    [Fact]
    public void Every_tool_reaches_the_model_with_a_name_and_a_description()
    {
        var tools = ToolsFor(new StubPayrollService());

        Assert.Equal(
            new[] { "CalculateNetPay", "ComparePayslips", "GetEmployee", "GetPayslip" },
            tools.Select(tool => tool.Name).Order());
        Assert.All(tools, tool => Assert.False(string.IsNullOrWhiteSpace(tool.Description)));
    }

    [Fact]
    public void No_tool_takes_an_identity_parameter()
    {
        foreach (var tool in ToolsFor(new StubPayrollService()))
        {
            var parameterNames = tool.JsonSchema.TryGetProperty("properties", out var properties)
                ? properties.EnumerateObject().Select(property => property.Name).ToList()
                : new List<string>();

            Assert.DoesNotContain(parameterNames, name =>
                name.Contains("employee", StringComparison.OrdinalIgnoreCase) ||
                name.Contains("tenant", StringComparison.OrdinalIgnoreCase) ||
                name.Contains("user", StringComparison.OrdinalIgnoreCase));
        }
    }

    [Fact]
    public void The_cancellation_token_is_not_shown_to_the_model()
    {
        var getPayslip = ToolsFor(new StubPayrollService()).Single(tool => tool.Name == "GetPayslip");

        Assert.DoesNotContain("cancellationToken", getPayslip.JsonSchema.GetRawText(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task A_tool_call_from_the_model_goes_to_the_payroll_service()
    {
        var stub = new StubPayrollService();
        var getPayslip = ToolsFor(stub).Single(tool => tool.Name == "GetPayslip");

        // The same call FunctionInvokingChatClient makes when the model asks for GetPayslip(2026, 11)
        await getPayslip.InvokeAsync(new AIFunctionArguments { ["year"] = 2026, ["month"] = 11 });

        Assert.Equal("payslip 2026-11", Assert.Single(stub.Calls));
    }

    [Fact]
    public async Task The_comparison_tool_passes_all_four_arguments()
    {
        var stub = new StubPayrollService();
        var compare = ToolsFor(stub).Single(tool => tool.Name == "ComparePayslips");

        await compare.InvokeAsync(new AIFunctionArguments
        {
            ["earlierYear"] = 2026,
            ["earlierMonth"] = 10,
            ["laterYear"] = 2026,
            ["laterMonth"] = 11,
        });

        Assert.Equal("compare 2026-10 2026-11", Assert.Single(stub.Calls));
    }
}