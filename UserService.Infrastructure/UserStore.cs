using CurrencyHub.Authentication;
using CurrencyHub.Persistence;
using Microsoft.EntityFrameworkCore;
using UserService.Application;
using UserService.Domain;

namespace UserService.Infrastructure;

public sealed class UserStore(CurrencyHubDbContext dbContext) : IUserStore, ITokenRevocationChecker
{
    public Task<UserAccount?> FindByNameAsync(string name, CancellationToken cancellationToken) =>
        dbContext.Users.SingleOrDefaultAsync(user => user.Name == name, cancellationToken);

    public async Task<bool> CreateUserAsync(UserAccount user, CancellationToken cancellationToken)
    {
        dbContext.Users.Add(user);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException)
        {
            dbContext.Entry(user).State = EntityState.Detached;
            return false;
        }
    }

    public async Task<FavoriteMutationResult> AddFavoriteAsync(Guid userId, string currencyId, CancellationToken cancellationToken)
    {
        if (!await dbContext.Currencies.AnyAsync(currency => currency.Id == currencyId, cancellationToken))
            return FavoriteMutationResult.CurrencyNotFound;

        if (await dbContext.Favorites.AnyAsync(favorite => favorite.UserId == userId && favorite.CurrencyId == currencyId, cancellationToken))
            return FavoriteMutationResult.AlreadyExists;

        dbContext.Favorites.Add(new UserFavorite { UserId = userId, CurrencyId = currencyId });
        await dbContext.SaveChangesAsync(cancellationToken);
        return FavoriteMutationResult.Success;
    }

    public async Task<FavoriteMutationResult> RemoveFavoriteAsync(Guid userId, string currencyId, CancellationToken cancellationToken)
    {
        var favorite = await dbContext.Favorites.SingleOrDefaultAsync(
            item => item.UserId == userId && item.CurrencyId == currencyId, cancellationToken);
        if (favorite is null)
            return FavoriteMutationResult.NotFound;

        dbContext.Favorites.Remove(favorite);
        await dbContext.SaveChangesAsync(cancellationToken);
        return FavoriteMutationResult.Success;
    }

    public async Task<IReadOnlyList<FavoriteCurrency>> GetFavoritesAsync(Guid userId, CancellationToken cancellationToken) =>
        await (from favorite in dbContext.Favorites
               join currency in dbContext.Currencies on favorite.CurrencyId equals currency.Id
               where favorite.UserId == userId
               orderby currency.Code
               select new FavoriteCurrency(currency.Id, currency.Code, currency.Name))
            .ToListAsync(cancellationToken);

    public async Task RevokeTokenAsync(string tokenId, DateTimeOffset expiresAt, CancellationToken cancellationToken)
    {
        var existing = await dbContext.RevokedTokens.FindAsync([tokenId], cancellationToken);
        if (existing is null)
            dbContext.RevokedTokens.Add(new RevokedToken { TokenId = tokenId, ExpiresAt = expiresAt });
        else
            existing.ExpiresAt = expiresAt;

        await dbContext.RevokedTokens.Where(token => token.ExpiresAt <= DateTimeOffset.UtcNow)
            .ExecuteDeleteAsync(cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task<bool> IsTokenRevokedAsync(string tokenId, CancellationToken cancellationToken) =>
        dbContext.RevokedTokens.AnyAsync(token => token.TokenId == tokenId && token.ExpiresAt > DateTimeOffset.UtcNow, cancellationToken); // для повышения производительности можно перенести в redis
}
