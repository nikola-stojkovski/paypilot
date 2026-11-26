namespace PayPilot.Api.Identity;

public sealed class DevelopmentUserOptions
{
    public const string SectionName = "DevelopmentUser";

    public string TenantId { get; set; } = string.Empty;
    public Guid EmployeeId { get; set; }
}