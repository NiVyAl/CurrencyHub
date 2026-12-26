using FinanceService.Domain;

namespace FinanceService.Application;

public sealed record GetFavoriteRatesQuery(Guid UserId);
public sealed record GetCurrenciesQuery;

public sealed class GetCurrenciesHandler(ICurrencyRateRepository repository)
{
    public Task<IReadOnlyList<CurrencyRate>> Handle(GetCurrenciesQuery query, CancellationToken cancellationToken) =>
        repository.GetCurrenciesAsync(cancellationToken);
}

public sealed class GetFavoriteRatesHandler(ICurrencyRateRepository repository)
{
    public Task<IReadOnlyList<CurrencyRate>> Handle(GetFavoriteRatesQuery query, CancellationToken cancellationToken) =>
        repository.GetFavoriteRatesAsync(query.UserId, cancellationToken);
}

public sealed class RefreshCurrencyRatesHandler(
    ICurrencyRateSource source,
    ICurrencyRateRepository repository)
{
    public async Task<int> Handle(CancellationToken cancellationToken)
    {
        var rates = await source.FetchRatesAsync(cancellationToken);
        await repository.UpsertRatesAsync(rates, cancellationToken);
        return rates.Count;
    }
}
