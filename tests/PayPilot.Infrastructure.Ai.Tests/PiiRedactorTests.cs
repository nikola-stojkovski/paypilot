using PayPilot.Infrastructure.Ai.Pipeline;

namespace PayPilot.Infrastructure.Ai.Tests;

public class PiiRedactorTests
{
    [Fact]
    public void Masks_an_email()
    {
        Assert.Equal("Write to [EMAIL] today.", PiiRedactor.Redact("Write to ana.petrovska@example.com today.", []));
    }

    [Theory]
    [InlineData("MK07250120000058984")]
    [InlineData("MK07 2501 2000 0058 984")]
    public void Masks_an_iban_with_or_without_spaces(string iban)
    {
        Assert.Equal("Salary goes to [IBAN] monthly.", PiiRedactor.Redact($"Salary goes to {iban} monthly.", []));
    }

    [Fact]
    public void Masks_an_embg()
    {
        Assert.Equal("EMBG [EMBG] is on file.", PiiRedactor.Redact("EMBG 0101990450006 is on file.", []));
    }

    [Fact]
    public void Leaves_payroll_amounts_and_dates_alone()
    {
        const string text = "Gross 2205.00, net 1367.10 MKD, period 2026-11-01.";

        Assert.Equal(text, PiiRedactor.Redact(text, []));
    }
}