using CurrencyHub.Authentication;
using CurrencyHub.Persistence;
using FinanceService.Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FinanceService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddFinanceInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<CurrencyHubDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<CurrencyRateRepository>();
        services.AddScoped<ICurrencyRateRepository>(provider => provider.GetRequiredService<CurrencyRateRepository>());
        services.AddScoped<ITokenRevocationChecker>(provider => provider.GetRequiredService<CurrencyRateRepository>());
        services.AddHostedService<CurrencyRateUpdateBackgroundService>();
        return services;
    }
}
