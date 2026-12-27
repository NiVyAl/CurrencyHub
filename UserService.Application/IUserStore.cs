using UserService.Domain;

namespace UserService.Application;

public interface IUserStore
{
    Task<UserAccount?> FindByNameAsync(string name, CancellationToken cancellationToken);
    Task<CreateUserResult> CreateUserAsync(UserAccount user, CancellationToken cancellationToken);
    Task<FavoriteMutationResult> AddFavoriteAsync(Guid userId, string currencyId, CancellationToken cancellationToken);
    Task<FavoriteMutationResult> RemoveFavoriteAsync(Guid userId, string currencyId, CancellationToken cancellationToken);
    Task<IReadOnlyList<FavoriteCurrency>> GetFavoritesAsync(Guid userId, CancellationToken cancellationToken);
    Task RevokeTokenAsync(string tokenId, DateTimeOffset expiresAt, CancellationToken cancellationToken);
    Task<bool> IsTokenRevokedAsync(string tokenId, CancellationToken cancellationToken);
}

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string passwordHash);
}

public interface ITokenIssuer
{
    IssuedToken Issue(Guid userId, string userName);
}

public sealed record IssuedToken(string Value, string TokenId, DateTimeOffset ExpiresAt);
public sealed record FavoriteCurrency(string Id, string Code, string Name);
public sealed record CreateUserResult(bool IsSuccess, string? Error = null, CreateUserFailure Failure = CreateUserFailure.None);
public enum CreateUserFailure { None, UserAlreadyExists, PersistenceError }
public enum FavoriteMutationResult { Success, CurrencyNotFound, AlreadyExists, NotFound }
