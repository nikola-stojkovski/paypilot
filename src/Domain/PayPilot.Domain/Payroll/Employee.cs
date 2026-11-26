namespace PayPilot.Domain.Payroll;

public sealed record Employee(
    Guid Id,
    string TenantId,
    string FirstName,
    string LastName,
    Country Country,
    decimal MonthlyBaseGross);