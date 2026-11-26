using PayPilot.Domain.Payroll;

namespace PayPilot.Domain.Tests;

public class NetPayTests
{
    [Fact]
    public void Calculates_tax_contributions_and_net()
    {
        var pay = NetPay.Calculate(3000m, Country.Serbia);

        Assert.Equal(300m, pay.IncomeTax);
        Assert.Equal(840m, pay.SocialContributions);
        Assert.Equal(1860m, pay.Net);
    }

    [Fact]
    public void Rounds_half_away_from_zero()
    {
        // 0.05 * 0.10 = 0.005: away from zero gives 0.01, rounding to even would give 0.00
        Assert.Equal(0.01m, NetPay.Calculate(0.05m, Country.Serbia).IncomeTax);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-100)]
    public void Rejects_a_gross_that_is_not_positive(int gross)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => NetPay.Calculate(gross, Country.Serbia));
    }

    [Fact]
    public void A_payslip_takes_its_deductions_from_NetPay()
    {
        var employee = new Employee(Guid.NewGuid(), "acme", "Ana", "Petrovska", Country.Macedonia, 2000m);

        var payslip = Payslip.Create(employee, new DateOnly(2026, 11, 1), 3000m, hasBonus: false);

        Assert.Equal(1860m, payslip.Net);
    }

    [Fact]
    public void A_payslip_period_is_the_first_of_a_month()
    {
        var employee = new Employee(Guid.NewGuid(), "acme", "Ana", "Petrovska", Country.Macedonia, 2000m);

        Assert.Throws<ArgumentException>(() => Payslip.Create(employee, new DateOnly(2026, 11, 15), 3000m, hasBonus: false));
    }

    [Fact]
    public void Unknown_country_codes_are_rejected()
    {
        Assert.Throws<ArgumentException>(() => Country.FromCode("XX"));
    }
}