using PayPilot.Application.Abstractions;
using PayPilot.Domain.Payroll;
using System.Globalization;

namespace PayPilot.Application.Payroll;

public interface IPayrollService
{
    Task<EmployeeProfile> GetMyProfileAsync(CancellationToken cancellationToken = default);

    Task<PayslipLookup> GetMyPayslipAsync(int year, int month, CancellationToken cancellationToken = default);

    Task<PayslipComparison> CompareMyPayslipsAsync(
        int earlierYear,
        int earlierMonth,
        int laterYear,
        int laterMonth,
        CancellationToken cancellationToken = default);

    Task<NetPayCalculation> CalculateMyNetPayAsync(decimal gross, CancellationToken cancellationToken = default);
}

/// <summary>
/// Payroll use cases for the signed-in employee. The API and the AI tools both call this,
/// so both get the same validation and the same tenant check.
/// </summary>
public sealed class PayrollService(IPayrollRepository repository, ICurrentUser user) : IPayrollService
{
    public async Task<EmployeeProfile> GetMyProfileAsync(CancellationToken cancellationToken = default)
    {
        var employee = await CurrentEmployeeAsync(cancellationToken);
        return new EmployeeProfile(employee.FirstName, employee.Country.Name, employee.Country.Currency, employee.MonthlyBaseGross);
    }

    public async Task<PayslipLookup> GetMyPayslipAsync(int year, int month, CancellationToken cancellationToken = default)
    {
        if (month is < 1 or > 12)
        {
            return PayslipLookup.NotFound($"Month must be between 1 and 12, got {month}.");
        }

        if (year is < 2000 or > 2100)
        {
            return PayslipLookup.NotFound($"Year must be a four-digit year, got {year}.");
        }

        var employee = await CurrentEmployeeAsync(cancellationToken);
        var period = new DateOnly(year, month, 1);
        var payslip = await repository.FindPayslipAsync(employee.Id, period, cancellationToken);

        return payslip is null
            ? PayslipLookup.NotFound(string.Create(CultureInfo.InvariantCulture, $"No payslip for {period:yyyy-MM}."))
            : PayslipLookup.From(payslip, employee.Country.Currency);
    }

    public async Task<PayslipComparison> CompareMyPayslipsAsync(
        int earlierYear,
        int earlierMonth,
        int laterYear,
        int laterMonth,
        CancellationToken cancellationToken = default)
    {
        var earlier = await GetMyPayslipAsync(earlierYear, earlierMonth, cancellationToken);
        var later = await GetMyPayslipAsync(laterYear, laterMonth, cancellationToken);

        if (!earlier.Found || !later.Found)
        {
            return PayslipComparison.NotFound(earlier.Message ?? later.Message!);
        }

        return PayslipComparison.Of(earlier.Payslip!, later.Payslip!);
    }

    public async Task<NetPayCalculation> CalculateMyNetPayAsync(decimal gross, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(gross, 1_000_000m);

        var employee = await CurrentEmployeeAsync(cancellationToken);
        var pay = NetPay.Calculate(gross, employee.Country);   // throws for gross <= 0

        return new NetPayCalculation(employee.Country.Currency, pay.Gross, pay.IncomeTax, pay.SocialContributions, pay.Net);
    }

    // Defence in depth: the employee must exist inside the user's own tenant
    private async Task<Employee> CurrentEmployeeAsync(CancellationToken cancellationToken) =>
        await repository.FindEmployeeAsync(user.TenantId, user.EmployeeId, cancellationToken)
        ?? throw new InvalidOperationException("The signed-in employee was not found in their tenant.");
}