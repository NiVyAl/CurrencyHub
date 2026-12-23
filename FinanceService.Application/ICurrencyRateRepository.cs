using FinanceService.Domain;

namespace FinanceService.Application;

public interface ICurrencyRateRepository
{
    Task UpsertRatesAsync(IReadOnlyCollection<CurrencyRate> rates, CancellationToken cancellationToken);
    Task<IReadOnlyList<CurrencyRate>> GetCurrenciesAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<CurrencyRate>> GetFavoriteRatesAsync(Guid userId, CancellationToken cancellationToken);
    Task<bool> IsTokenRevokedAsync(string tokenId, CancellationToken cancellationToken);
}

public interface ICurrencyRateSource
{
    Task<IReadOnlyList<CurrencyRate>> FetchRatesAsync(CancellationToken cancellationToken);
}
