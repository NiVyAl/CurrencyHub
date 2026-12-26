using FinanceService.Application;

namespace FinanceService.Api;

public sealed class CurrencyRateUpdater(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<CurrencyRateUpdater> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var intervalHours = configuration.GetValue("CurrencyUpdate:IntervalHours", 24d);
        var interval = TimeSpan.FromHours(Math.Clamp(intervalHours, 1, 24));

        while (!stoppingToken.IsCancellationRequested)
        {
            var succeeded = false;
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var source = scope.ServiceProvider.GetRequiredService<ICurrencyRateSource>();
                var handler = scope.ServiceProvider.GetRequiredService<UpdateCurrencyRatesHandler>();
                var rates = await source.FetchRatesAsync(stoppingToken);
                await handler.Handle(new UpdateCurrencyRatesCommand(rates), stoppingToken);
                succeeded = true;
                logger.LogInformation("Updated {CurrencyCount} currency rates from the CBR.", rates.Count);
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
