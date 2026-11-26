using PayPilot.Domain.Payroll;

namespace PayPilot.Application.Abstractions;

public interface IPayrollRepository
{
    /// <summary>Finds an employee only inside the given tenant.</summary>
    Task<Employee?> FindEmployeeAsync(string tenantId, Guid employeeId, CancellationToken cancellationToken);

    Task<Payslip?> FindPayslipAsync(Guid employeeId, DateOnly period, CancellationToken cancellationToken);
}