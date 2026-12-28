using CurrencyHub.Authentication;
using CurrencyHub.Persistence;
using FinanceService.Application;
using FinanceService.Domain;
using Microsoft.EntityFrameworkCore;

namespace FinanceService.Infrastructure;

public sealed class CurrencyRateRepository(CurrencyHubDbContext dbContext) : ICurrencyRateRepository, ITokenRevocationChecker
{
    public async Task UpsertRatesAsync(IReadOnlyCollection<CurrencyRate> rates, CancellationToken cancellationToken)
    {
        var ids = rates.Select(rate => rate.Id).ToArray();
        var existing = await dbContext.Currencies.Where(currency => ids.Contains(currency.Id)).ToDictionaryAsync(currency => currency.Id, cancellationToken);

        foreach (var rate in rates)
        {
            if (existing.TryGetValue(rate.Id, out var currency))
            {
                currency.Code = rate.Code;
                currency.Name = rate.Name;
                currency.Rate = rate.Rate;
                currency.UpdatedAt = rate.UpdatedAt;
            }
            else
            {
                dbContext.Currencies.Add(new CurrencyRecord
                {
                    Id = rate.Id,
                    Code = rate.Code,
                    Name = rate.Name,
                    Rate = rate.Rate,
                    UpdatedAt = rate.UpdatedAt
                });
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<CurrencyRate>> GetFavoriteRatesAsync(Guid userId, CancellationToken cancellationToken) =>
        await (from favorite in dbContext.Favorites.AsNoTracking()
               join currency in dbContext.Currencies.AsNoTracking() on favorite.CurrencyId equals currency.Id
               where favorite.UserId == userId
               orderby currency.Code
               select new CurrencyRate(currency.Id, currency.Code, currency.Name, currency.Rate, currency.UpdatedAt))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<CurrencyRate>> GetCurrenciesAsync(CancellationToken cancellationToken) =>
        await dbContext.Currencies.AsNoTracking()
            .OrderBy(currency => currency.Code)
            .Select(currency => new CurrencyRate(currency.Id, currency.Code, currency.Name, currency.Rate, currency.UpdatedAt))
            .ToListAsync(cancellationToken);

    public Task<bool> IsTokenRevokedAsync(string tokenId, CancellationToken cancellationToken)
    {
        var expirationCutoff = DateTimeOffset.UtcNow - JwtAuthenticationSettings.ClockSkew;
        return dbContext.RevokedTokens.AnyAsync(
            token => token.TokenId == tokenId && token.ExpiresAt > expirationCutoff,
            cancellationToken);
    }
}
