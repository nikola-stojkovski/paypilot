using PayPilot.Application.Abstractions;
using PayPilot.Application.Payroll;
using PayPilot.Domain.Payroll;

namespace PayPilot.Application.Tests;

public class PayrollServiceTests
{
    private static readonly Employee Me =
        new(Guid.Parse("11111111-1111-1111-1111-111111111111"), "acme", "Ana", "Petrovska", Country.Serbia, 2250m);

    private static readonly Payslip October = Payslip.Create(Me, new DateOnly(2026, 10, 1), 2281.16m, hasBonus: false);
    private static readonly Payslip November = Payslip.Create(Me, new DateOnly(2026, 11, 1), 2223.26m, hasBonus: false);

    private static readonly PayrollService Service = ServiceFor(Me.TenantId, Me.Id);

    private static PayrollService ServiceFor(string tenantId, Guid employeeId) =>
        new(new FakePayrollRepository([Me], [October, November]), new FixedCurrentUser(tenantId, employeeId));

    [Fact]
    public async Task Returns_the_signed_in_employees_payslip_with_its_currency()
    {
        var lookup = await Service.GetMyPayslipAsync(2026, 11);

        Assert.True(lookup.Found);
        Assert.Equal(November.Net, lookup.Payslip!.Net);
        Assert.Equal("RSD", lookup.Payslip.Currency);
    }

    [Fact]
    public async Task Reports_a_missing_month_as_a_result()
    {
        var lookup = await Service.GetMyPayslipAsync(2025, 11);

        Assert.False(lookup.Found);
        Assert.Equal("No payslip for 2025-11.", lookup.Message);
    }

    [Fact]
    public async Task Turns_an_invalid_month_into_a_message()
    {
        var lookup = await Service.GetMyPayslipAsync(2026, 13);

        Assert.False(lookup.Found);
        Assert.Contains("between 1 and 12", lookup.Message);
    }

    [Fact]
    public async Task Compares_two_months_in_code()
    {
        var comparison = await Service.CompareMyPayslipsAsync(2026, 10, 2026, 11);

        Assert.True(comparison.Found);
        Assert.Equal(November.Net - October.Net, comparison.Change!.Net);
    }

    [Fact]
    public async Task Calculates_net_pay_in_the_employees_currency()
    {
        var calculation = await Service.CalculateMyNetPayAsync(3000m);

        Assert.Equal(1860m, calculation.Net);
        Assert.Equal("RSD", calculation.Currency);
    }

    [Fact]
    public async Task The_profile_gives_the_country_name()
    {
        var profile = await Service.GetMyProfileAsync();

        Assert.Equal("Serbia", profile.Country);
    }

    [Fact]
    public async Task A_user_from_another_tenant_gets_nothing()
    {
        var wrongTenant = ServiceFor("globex", Me.Id);

        await Assert.ThrowsAsync<InvalidOperationException>(() => wrongTenant.GetMyProfileAsync());
    }
}

internal sealed class FakePayrollRepository(IReadOnlyList<Employee> employees, IReadOnlyList<Payslip> payslips) : IPayrollRepository
{
    public Task<Employee?> FindEmployeeAsync(string tenantId, Guid employeeId, CancellationToken cancellationToken) =>
        Task.FromResult(employees.SingleOrDefault(e => e.TenantId == tenantId && e.Id == employeeId));

    public Task<Payslip?> FindPayslipAsync(Guid employeeId, DateOnly period, CancellationToken cancellationToken) =>
        Task.FromResult(payslips.SingleOrDefault(p => p.EmployeeId == employeeId && p.Period == period));
}

internal sealed record FixedCurrentUser(string TenantId, Guid EmployeeId) : ICurrentUser;