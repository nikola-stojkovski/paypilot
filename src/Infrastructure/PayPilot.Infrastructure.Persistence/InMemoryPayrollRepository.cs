using PayPilot.Application.Abstractions;
using PayPilot.Domain.Payroll;
using PayPilot.Infrastructure.Persistence.Synthetic;

namespace PayPilot.Infrastructure.Persistence;

/// <summary>
/// Serves the synthetic data from memory. Replaced by EF Core + PostgreSQL when the data has to persist.
/// </summary>
public sealed class InMemoryPayrollRepository : IPayrollRepository
{
    public Task<Employee?> FindEmployeeAsync(string tenantId, Guid employeeId, CancellationToken cancellationToken) =>
        Task.FromResult(SyntheticPayroll.Employees.SingleOrDefault(e => e.TenantId == tenantId && e.Id == employeeId));

    public Task<Payslip?> FindPayslipAsync(Guid employeeId, DateOnly period, CancellationToken cancellationToken) =>
        Task.FromResult(SyntheticPayroll.Payslips.SingleOrDefault(p => p.EmployeeId == employeeId && p.Period == period));
}