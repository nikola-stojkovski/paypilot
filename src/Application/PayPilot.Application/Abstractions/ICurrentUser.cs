namespace PayPilot.Application.Abstractions;

/// <summary>
/// The signed-in employee. Comes from authentication, never from a request body or from a model.
/// </summary>
public interface ICurrentUser
{
    string TenantId { get; }
    Guid EmployeeId { get; }
}