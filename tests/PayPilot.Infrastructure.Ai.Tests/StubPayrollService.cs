using PayPilot.Application.Payroll;

namespace PayPilot.Infrastructure.Ai.Tests;

/// <summary>Records every call so tests can check what a tool asked the service for.</summary>
internal sealed class StubPayrollService : IPayrollService
{
    public List<string> Calls { get; } = [];

    public Task<EmployeeProfile> GetMyProfileAsync(CancellationToken cancellationToken = default)
    {
        Calls.Add("profile");
        return Task.FromResult(new EmployeeProfile("Ana", "Macedonia", "MKD", 2250m));
    }

    public Task<PayslipLookup> GetMyPayslipAsync(int year, int month, CancellationToken cancellationToken = default)
    {
        Calls.Add($"payslip {year}-{month}");
        return Task.FromResult(PayslipLookup.NotFound("stub"));
    }

    public Task<PayslipComparison> CompareMyPayslipsAsync(
        int earlierYear,
        int earlierMonth,
        int laterYear,
        int laterMonth,
        CancellationToken cancellationToken = default)
    {
        Calls.Add($"compare {earlierYear}-{earlierMonth} {laterYear}-{laterMonth}");
        return Task.FromResult(PayslipComparison.NotFound("stub"));
    }

    public Task<NetPayCalculation> CalculateMyNetPayAsync(decimal gross, CancellationToken cancellationToken = default)
    {
        Calls.Add($"calculate {gross}");
        return Task.FromResult(new NetPayCalculation("MKD", gross, 0m, 0m, gross));
    }
}