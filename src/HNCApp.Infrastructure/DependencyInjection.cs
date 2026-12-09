using HNCApp.Application.Abstractions;
using HNCApp.Infrastructure.Persistence;
using HNCApp.Infrastructure.Persistence.Repositories;
using HNCApp.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace HNCApp.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Falta la cadena de conexión 'Default'.");

        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IUserAccountStore, UserAccountStore>();
        services.AddScoped<DbSeeder>();

        return services;
    }
}
