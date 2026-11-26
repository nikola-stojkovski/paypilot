using PayPilot.Application.Abstractions;

namespace PayPilot.Api.Identity;

public static class ServiceRegistration
{
    public static IHostApplicationBuilder AddPayPilotIdentity(this IHostApplicationBuilder builder)
    {
        // Fail closed: outside Development there is no ICurrentUser until real authentication exists,
        // so anything that needs the signed-in user fails instead of serving someone's data.
        if (!builder.Environment.IsDevelopment())
        {
            return builder;
        }

        builder.Services.AddOptions<DevelopmentUserOptions>()
            .BindConfiguration(DevelopmentUserOptions.SectionName)
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.TenantId) && options.EmployeeId != Guid.Empty,
                "DevelopmentUser:TenantId and DevelopmentUser:EmployeeId must be set.")
            .ValidateOnStart();

        builder.Services.AddScoped<ICurrentUser, DevelopmentCurrentUser>();

        return builder;
    }
}