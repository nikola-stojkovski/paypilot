using PayPilot.Domain.Payroll;

namespace PayPilot.Infrastructure.Persistence.Synthetic;

/// <summary>
/// Fixed synthetic payroll data: two tenants, five employees, twelve payslips each for 2026.
/// Hand-picked so demo questions have known answers: November is lower than October, May is higher than April.
/// </summary>
public static class SyntheticPayroll
{
    public const string Acme = "acme";
    public const string Globex = "globex";

    public static readonly Guid AnaPetrovskaId = Guid.Parse("00000000-0000-4000-8000-000000000001");
    public static readonly Guid MarkoNikolovskiId = Guid.Parse("00000000-0000-4000-8000-000000000002");
    public static readonly Guid ElenaStojanovaId = Guid.Parse("00000000-0000-4000-8000-000000000003");
    public static readonly Guid MilicaJovanovicId = Guid.Parse("00000000-0000-4000-8000-000000000004");
    public static readonly Guid StefanPetrovicId = Guid.Parse("00000000-0000-4000-8000-000000000005");

    // Month-to-month variation (overtime, unpaid leave). December adds a 50% bonus on top.
    private static readonly decimal[] MonthlyFactors =
        [1.00m, 1.02m, 1.01m, 1.02m, 1.03m, 1.00m, 1.01m, 1.00m, 0.99m, 1.03m, 0.98m, 1.00m];

    private const decimal DecemberBonus = 1.5m;

    public static IReadOnlyList<Employee> Employees { get; } =
    [
        new(AnaPetrovskaId, Acme, "Ana", "Petrovska", Country.Macedonia, 2250m),
        new(MarkoNikolovskiId, Acme, "Marko", "Nikolovski", Country.Macedonia, 3100m),
        new(ElenaStojanovaId, Acme, "Elena", "Stojanova", Country.Macedonia, 2800m),
        new(MilicaJovanovicId, Globex, "Milica", "Jovanovic", Country.Serbia, 2600m),
        new(StefanPetrovicId, Globex, "Stefan", "Petrovic", Country.Serbia, 2400m),
    ];

    public static IReadOnlyList<Payslip> Payslips { get; } = Employees.SelectMany(PayslipsFor2026).ToList();

    private static IEnumerable<Payslip> PayslipsFor2026(Employee employee)
    {
        for (var month = 1; month <= 12; month++)
        {
            var isDecember = month == 12;
            var gross = Math.Round(
                employee.MonthlyBaseGross * MonthlyFactors[month - 1] * (isDecember ? DecemberBonus : 1m),
                2,
                MidpointRounding.AwayFromZero);

            yield return Payslip.Create(employee, new DateOnly(2026, month, 1), gross, hasBonus: isDecember);
        }
    }
}