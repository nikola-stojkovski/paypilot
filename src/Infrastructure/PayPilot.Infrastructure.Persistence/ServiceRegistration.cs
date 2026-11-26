using Microsoft.Extensions.DependencyInjection;
using PayPilot.Application.Abstractions;

namespace PayPilot.Infrastructure.Persistence;

public static class ServiceRegistration
{
    public static IServiceCollection AddPayPilotPersistence(this IServiceCollection services)
    {
        services.AddSingleton<IPayrollRepository, InMemoryPayrollRepository>();
        return services;
    }
}