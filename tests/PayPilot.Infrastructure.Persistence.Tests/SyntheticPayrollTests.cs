using PayPilot.Infrastructure.Persistence.Synthetic;

namespace PayPilot.Infrastructure.Persistence.Tests;

public class SyntheticPayrollTests
{
    private static decimal NetOf(Guid employeeId, int month) =>
        SyntheticPayroll.Payslips.Single(p => p.EmployeeId == employeeId && p.Period == new DateOnly(2026, month, 1)).Net;

    [Fact]
    public void Every_employee_has_twelve_payslips_for_2026()
    {
        Assert.Equal(5, SyntheticPayroll.Employees.Count);
        Assert.All(
            SyntheticPayroll.Payslips.GroupBy(p => p.EmployeeId),
            payslips => Assert.Equal(12, payslips.Count()));
    }

    [Fact]
    public void Anas_november_net_is_lower_than_october()
    {
        // "Why is my November net pay lower?" must have a true premise
        Assert.True(NetOf(SyntheticPayroll.AnaPetrovskaId, 11) < NetOf(SyntheticPayroll.AnaPetrovskaId, 10));
    }

    [Fact]
    public void Anas_may_net_is_higher_than_april()
    {
        // "Why is my May net pay lower than April?" must stay a false premise
        Assert.True(NetOf(SyntheticPayroll.AnaPetrovskaId, 5) > NetOf(SyntheticPayroll.AnaPetrovskaId, 4));
    }

    [Fact]
    public void Only_december_has_a_bonus()
    {
        Assert.All(SyntheticPayroll.Payslips, p => Assert.Equal(p.Period.Month == 12, p.HasBonus));
    }

    [Fact]
    public async Task The_repository_never_finds_an_employee_in_another_tenant()
    {
        var repository = new InMemoryPayrollRepository();

        Assert.NotNull(await repository.FindEmployeeAsync(SyntheticPayroll.Acme, SyntheticPayroll.AnaPetrovskaId, default));
        Assert.Null(await repository.FindEmployeeAsync(SyntheticPayroll.Globex, SyntheticPayroll.AnaPetrovskaId, default));
    }
}