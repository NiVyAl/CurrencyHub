using CurrencyHub.Authentication;
using CurrencyHub.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;
using UserService.Application;
using UserService.Domain;

namespace UserService.Infrastructure;

public sealed class UserStore(CurrencyHubDbContext dbContext, ILogger<UserStore> logger) : IUserStore, ITokenRevocationChecker
{
    public Task<UserAccount?> FindByNameAsync(string name, CancellationToken cancellationToken) =>
        dbContext.Users.SingleOrDefaultAsync(user => user.Name == name, cancellationToken);

    public async Task<CreateUserResult> CreateUserAsync(UserAccount user, CancellationToken cancellationToken)
    {
        dbContext.Users.Add(user);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return new(true);
        }
        catch (DbUpdateException exception)
        {
            dbContext.Entry(user).State = EntityState.Detached;
            if (exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "user_name_key"
            })
                return new(false, "A user with this name already exists.", CreateUserFailure.UserAlreadyExists);

            logger.LogError(exception, "Failed to create user {UserName}.", user.Name);
            return new(false, "Could not create user.", CreateUserFailure.PersistenceError);
        }
    }

    public async Task<FavoriteMutationResult> AddFavoriteAsync(Guid userId, string currencyId, CancellationToken cancellationToken)
    {
        if (!await dbContext.Currencies.AnyAsync(currency => currency.Id == currencyId, cancellationToken))
            return FavoriteMutationResult.CurrencyNotFound;

        if (await dbContext.Favorites.AnyAsync(favorite => favorite.UserId == userId && favorite.CurrencyId == currencyId, cancellationToken))
            return FavoriteMutationResult.AlreadyExists;

        var favorite = new UserFavorite { UserId = userId, CurrencyId = currencyId };
        dbContext.Favorites.Add(favorite);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return FavoriteMutationResult.Success;
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "user_favorite_currency_pkey"
        })
        {
            dbContext.Entry(favorite).State = EntityState.Detached;
            return FavoriteMutationResult.AlreadyExists;
        }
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

        var expirationCutoff = DateTimeOffset.UtcNow - JwtAuthenticationSettings.ClockSkew;
        await dbContext.RevokedTokens.Where(token => token.ExpiresAt <= expirationCutoff)
            .ExecuteDeleteAsync(cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task<bool> IsTokenRevokedAsync(string tokenId, CancellationToken cancellationToken)
    {
        var expirationCutoff = DateTimeOffset.UtcNow - JwtAuthenticationSettings.ClockSkew;
        return dbContext.RevokedTokens.AnyAsync(
            token => token.TokenId == tokenId && token.ExpiresAt > expirationCutoff,
            cancellationToken);
    }
}
