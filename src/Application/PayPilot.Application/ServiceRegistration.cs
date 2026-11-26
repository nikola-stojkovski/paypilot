using Microsoft.Extensions.DependencyInjection;
using PayPilot.Application.Payroll;

namespace PayPilot.Application;

public static class ServiceRegistration
{
    public static IServiceCollection AddPayPilotApplication(this IServiceCollection services)
    {
        services.AddScoped<IPayrollService, PayrollService>();

        return services;
    }
}