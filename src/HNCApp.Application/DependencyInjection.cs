using HNCApp.Application.Contacts;
using HNCApp.Application.Users;
using Microsoft.Extensions.DependencyInjection;

namespace HNCApp.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<UserManagementService>();
        services.AddScoped<AuthenticationService>();
        services.AddScoped<ContactService>();
        services.AddScoped<ContactPhotoService>();
        services.AddScoped<ContactImportService>();
        services.AddSingleton<PhoneNumberService>();
        return services;
    }
}
