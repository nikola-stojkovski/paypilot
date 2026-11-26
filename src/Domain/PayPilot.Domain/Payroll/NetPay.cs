namespace PayPilot.Domain.Payroll;

public sealed record NetPayBreakdown(decimal Gross, decimal IncomeTax, decimal SocialContributions, decimal Net);

/// <summary>
/// The only place net pay is calculated. The model never does payroll maths.
/// </summary>
public static class NetPay
{
    public static NetPayBreakdown Calculate(decimal gross, Country country)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(gross);

        // Payroll rounds half away from zero (0.005 -> 0.01), not to even like Math.Round's default
        var tax = Math.Round(gross * country.IncomeTaxRate, 2, MidpointRounding.AwayFromZero);
        var social = Math.Round(gross * country.SocialContributionRate, 2, MidpointRounding.AwayFromZero);

        return new NetPayBreakdown(gross, tax, social, gross - tax - social);
    }
}