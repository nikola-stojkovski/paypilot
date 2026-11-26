using Microsoft.Extensions.AI;
using PayPilot.Application.Payroll;
using System.ComponentModel;

namespace PayPilot.Infrastructure.Ai.Tools;

/// <summary>
/// The tools the model can call. Thin adapters: a description for the model, then a call to IPayrollService.
/// No tool takes an employee or tenant: the signed-in user comes from ICurrentUser inside the service.
/// </summary>
public sealed class PayrollTools(IPayrollService payroll)
{
    [Description("Gets the signed-in employee's profile: first name, the country they are paid in, the currency of their pay and their monthly base gross pay. Use it for any question about the employee themselves.")]
    public Task<EmployeeProfile> GetEmployee(CancellationToken cancellationToken) =>
        payroll.GetMyProfileAsync(cancellationToken);

    [Description("Gets the signed-in employee's payslip for one month. Returns Found = false with a message when there is no payslip.")]
    public Task<PayslipLookup> GetPayslip(
        [Description("Four-digit year, for example 2026.")] int year,
        [Description("Month number from 1 to 12.")] int month,
        CancellationToken cancellationToken) =>
        payroll.GetMyPayslipAsync(year, month, cancellationToken);

    [Description("Compares two of the signed-in employee's payslips and returns both, plus the change in gross, tax, contributions and net (later minus earlier). Use it for any question that compares months, such as why pay went up or down.")]
    public Task<PayslipComparison> ComparePayslips(
        [Description("Four-digit year of the earlier month.")] int earlierYear,
        [Description("Earlier month number from 1 to 12.")] int earlierMonth,
        [Description("Four-digit year of the later month.")] int laterYear,
        [Description("Later month number from 1 to 12.")] int laterMonth,
        CancellationToken cancellationToken) =>
        payroll.CompareMyPayslipsAsync(earlierYear, earlierMonth, laterYear, laterMonth, cancellationToken);

    [Description("Calculates income tax, social contributions and net pay for a monthly gross amount, in the employee's currency. Use it for every 'what if' question about pay.")]
    public Task<NetPayCalculation> CalculateNetPay(
        [Description("Monthly gross pay as a plain number, without a currency symbol.")] decimal gross,
        CancellationToken cancellationToken) =>
        payroll.CalculateMyNetPayAsync(gross, cancellationToken);

    // CancellationToken parameters are filled in by the framework and never shown to the model
    public IList<AITool> AsAITools() =>
    [
        AIFunctionFactory.Create(GetEmployee),
        AIFunctionFactory.Create(GetPayslip),
        AIFunctionFactory.Create(ComparePayslips),
        AIFunctionFactory.Create(CalculateNetPay),
    ];
}