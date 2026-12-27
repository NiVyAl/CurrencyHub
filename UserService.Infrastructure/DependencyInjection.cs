using CurrencyHub.Authentication;
using CurrencyHub.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using UserService.Application;

namespace UserService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddUserInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<CurrencyHubDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<UserStore>();
        services.AddScoped<IUserStore>(provider => provider.GetRequiredService<UserStore>());
        services.AddScoped<ITokenRevocationChecker>(provider => provider.GetRequiredService<UserStore>());
        services.AddSingleton<IPasswordHasher, BCryptPasswordHasher>();
        return services;
    }
}
