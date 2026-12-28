using System.Globalization;
using FinanceService.Application;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace FinanceService.Infrastructure;

public sealed class CurrencyRateUpdateBackgroundService(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<CurrencyRateUpdateBackgroundService> logger) : BackgroundService // NOTE для более стабильного обновления курсов валют можно выделить в отдельное hangfire приложение
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var configuredInterval = configuration["CurrencyUpdate:IntervalHours"];
        var intervalHours = configuredInterval is null
            ? 24d
            : double.Parse(configuredInterval, CultureInfo.InvariantCulture);
        var interval = TimeSpan.FromHours(Math.Clamp(intervalHours, 1, 24));

        while (!stoppingToken.IsCancellationRequested)
        {
            var succeeded = false;
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var handler = scope.ServiceProvider.GetRequiredService<RefreshCurrencyRatesHandler>();
                var currencyCount = await handler.Handle(stoppingToken);
                succeeded = true;
                logger.LogInformation("Updated {CurrencyCount} currency rates from the CBR.", currencyCount);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Currency rate update failed.");
            }

            try
            {
                using var timer = new PeriodicTimer(succeeded ? interval : TimeSpan.FromMinutes(5));
                if (!await timer.WaitForNextTickAsync(stoppingToken))
                    break;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }
}
