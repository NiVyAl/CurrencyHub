using FinanceService.Domain;

namespace FinanceService.Application;

public sealed record GetFavoriteRatesQuery(Guid UserId);
public sealed record GetCurrenciesQuery;
public sealed record UpdateCurrencyRatesCommand(IReadOnlyCollection<CurrencyRate> Rates);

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

public sealed class UpdateCurrencyRatesHandler(ICurrencyRateRepository repository)
{
    public Task Handle(UpdateCurrencyRatesCommand command, CancellationToken cancellationToken) =>
        repository.UpsertRatesAsync(command.Rates, cancellationToken);
}
