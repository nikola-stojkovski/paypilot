namespace PayPilot.Domain.Payroll;

/// <summary>
/// A country PayPilot runs payroll for. The rates are illustrative, for synthetic data only, not real tax law.
/// </summary>
public sealed record Country(string Code, string Name, string Currency, decimal IncomeTaxRate, decimal SocialContributionRate)
{
    public static readonly Country Macedonia = new("MK", "Macedonia", "MKD", 0.10m, 0.28m);
    public static readonly Country Serbia = new("RS", "Serbia", "RSD", 0.10m, 0.28m);

    public static IReadOnlyList<Country> All { get; } = [Macedonia, Serbia];

    public static Country FromCode(string code) =>
        All.SingleOrDefault(country => country.Code == code)
        ?? throw new ArgumentException($"Unknown country code '{code}'.", nameof(code));
}