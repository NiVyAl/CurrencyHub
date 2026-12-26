using FinanceService.Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FinanceService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddFinanceInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<FinanceDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<ICurrencyRateRepository, CurrencyRateRepository>();
        services.AddHostedService<CurrencyRateUpdateBackgroundService>();
        return services;
    }
}
