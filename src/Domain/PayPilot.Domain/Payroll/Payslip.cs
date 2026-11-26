namespace PayPilot.Domain.Payroll;

public sealed record Payslip(
    Guid EmployeeId,
    DateOnly Period,
    decimal Gross,
    decimal IncomeTax,
    decimal SocialContributions,
    decimal Net,
    bool HasBonus)
{
    /// <summary>Creates a payslip whose deductions always come from NetPay, never from the caller.</summary>
    public static Payslip Create(Employee employee, DateOnly period, decimal gross, bool hasBonus)
    {
        if (period.Day != 1)
        {
            throw new ArgumentException("A payslip period is the first day of a month.", nameof(period));
        }

        var pay = NetPay.Calculate(gross, employee.Country);
        return new Payslip(employee.Id, period, pay.Gross, pay.IncomeTax, pay.SocialContributions, pay.Net, hasBonus);
    }
}