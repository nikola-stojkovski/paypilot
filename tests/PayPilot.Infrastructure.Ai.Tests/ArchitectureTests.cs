using PayPilot.Application.Payroll;
using PayPilot.Domain.Payroll;

namespace PayPilot.Infrastructure.Ai.Tests;

public class ArchitectureTests
{
    // Provider SDKs. Only Infrastructure.Ai may reference them.
    private static readonly string[] ProviderAssemblyPrefixes =
    [
        "OllamaSharp",
        "OpenAI",
        "Microsoft.Extensions.AI.OpenAI",
        "Azure.AI",
        "CommunityToolkit.Aspire",
    ];

    private static List<string> ReferencesOf(Type typeInAssembly) =>
        typeInAssembly.Assembly.GetReferencedAssemblies().Select(assembly => assembly.Name ?? string.Empty).ToList();

    [Theory]
    [InlineData(typeof(Payslip))]
    [InlineData(typeof(IPayrollService))]
    public void Domain_and_Application_reference_no_AI_provider(Type typeInAssembly)
    {
        var providerReferences = ReferencesOf(typeInAssembly)
            .Where(name => ProviderAssemblyPrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.Ordinal)))
            .ToList();

        Assert.Empty(providerReferences);
    }

    [Fact]
    public void Domain_references_no_other_PayPilot_project()
    {
        Assert.DoesNotContain(ReferencesOf(typeof(Payslip)), name => name.StartsWith("PayPilot.", StringComparison.Ordinal));
    }

    [Fact]
    public void Application_does_not_reference_infrastructure()
    {
        Assert.DoesNotContain(ReferencesOf(typeof(IPayrollService)), name => name.StartsWith("PayPilot.Infrastructure", StringComparison.Ordinal));
    }
}