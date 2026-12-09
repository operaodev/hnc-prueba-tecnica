using HNCApp.Application.Users;
using Microsoft.Extensions.DependencyInjection;

namespace HNCApp.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<UserManagementService>();
        return services;
    }
}
