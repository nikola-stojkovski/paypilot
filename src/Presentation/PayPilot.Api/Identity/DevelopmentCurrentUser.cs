using Microsoft.Extensions.Options;
using PayPilot.Application.Abstractions;

namespace PayPilot.Api.Identity;

/// <summary>
/// Stand-in for authentication: every request is the employee from configuration. Development only.
/// </summary>
public sealed class DevelopmentCurrentUser(IOptions<DevelopmentUserOptions> options) : ICurrentUser
{
    public string TenantId => options.Value.TenantId;
    public Guid EmployeeId => options.Value.EmployeeId;
}