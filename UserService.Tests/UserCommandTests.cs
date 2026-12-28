using UserService.Application;
using UserService.Domain;

namespace UserService.Tests;

public sealed class UserCommandTests
{
    [Fact]
    public async Task RegisterUser_hashesPasswordAndStoresAccount()
    {
        var store = new FakeUserStore();
        var handler = new RegisterUserHandler(store, new FakePasswordHasher());

        var result = await handler.Handle(new RegisterUserCommand("  alice  ", "secure-pass"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        var user = await store.FindByNameAsync("alice", CancellationToken.None);
        Assert.Equal("hashed:secure-pass", user?.PasswordHash);
    }

    [Fact]
    public async Task RegisterUser_acceptsShortNonEmptyNameAndPassword()
    {
        var store = new FakeUserStore();
        var handler = new RegisterUserHandler(store, new FakePasswordHasher());

        var result = await handler.Handle(new RegisterUserCommand("a", "p"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        var user = await store.FindByNameAsync("a", CancellationToken.None);
        Assert.Equal("hashed:p", user?.PasswordHash);
    }

    [Fact]
    public async Task RegisterUser_returnsStoreErrorWhenCreationFails()
    {
        var store = new FakeUserStore { ResultToReturn = new(false, "Could not create user.", CreateUserFailure.PersistenceError) };
        var handler = new RegisterUserHandler(store, new FakePasswordHasher());

        var result = await handler.Handle(new RegisterUserCommand("alice", "secure-pass"), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("Could not create user.", result.Error);
        Assert.Equal(CreateUserFailure.PersistenceError, result.Failure);
    }

    [Fact]
    public async Task RegisterUser_returnsConflictWhenNameAlreadyExistsWithoutAttemptingAnotherInsert()
    {
        var store = new FakeUserStore();
        var existing = new UserAccount(Guid.NewGuid(), "alice", "hashed:old", DateTimeOffset.UtcNow);
        await store.CreateUserAsync(existing, CancellationToken.None);
        var initialCreateAttempts = store.CreateAttempts;
        var handler = new RegisterUserHandler(store, new FakePasswordHasher());

        var result = await handler.Handle(new RegisterUserCommand(" alice ", "secure-pass"), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(CreateUserFailure.UserAlreadyExists, result.Failure);
        Assert.Equal(initialCreateAttempts, store.CreateAttempts);
    }

    [Fact]
    public async Task LoginUser_returnsTokenOnlyForValidPassword()
    {
        var store = new FakeUserStore();
        var account = new UserAccount(Guid.NewGuid(), "alice", "hashed:secure-pass", DateTimeOffset.UtcNow);
        await store.CreateUserAsync(account, CancellationToken.None);
        var handler = new LoginUserHandler(store, new FakePasswordHasher(), new FakeTokenIssuer());

        var token = await handler.Handle(new LoginUserCommand("alice", "secure-pass"), CancellationToken.None);
        var invalidToken = await handler.Handle(new LoginUserCommand("alice", "wrong-pass"), CancellationToken.None);

        Assert.NotNull(token);
        Assert.Equal("test-token", token.Value);
        Assert.Null(invalidToken);
    }

    [Fact]
    public async Task AddFavoriteHandler_forwardsCommandAndReturnsStoreResult()
    {
        var userId = Guid.NewGuid();
        var store = new FakeUserStore { AddFavoriteResult = FavoriteMutationResult.AlreadyExists };
        var handler = new AddFavoriteHandler(store);

        var result = await handler.Handle(new AddFavoriteCommand(userId, "R01235"), CancellationToken.None);

        Assert.Equal(FavoriteMutationResult.AlreadyExists, result);
        Assert.Equal(userId, store.AddFavoriteUserId);
        Assert.Equal("R01235", store.AddFavoriteCurrencyId);
    }

    [Fact]
    public async Task RemoveFavoriteHandler_forwardsCommandAndReturnsStoreResult()
    {
        var userId = Guid.NewGuid();
        var store = new FakeUserStore { RemoveFavoriteResult = FavoriteMutationResult.NotFound };
        var handler = new RemoveFavoriteHandler(store);

        var result = await handler.Handle(new RemoveFavoriteCommand(userId, "R01235"), CancellationToken.None);

        Assert.Equal(FavoriteMutationResult.NotFound, result);
        Assert.Equal(userId, store.RemoveFavoriteUserId);
        Assert.Equal("R01235", store.RemoveFavoriteCurrencyId);
    }

    [Fact]
    public async Task GetFavoritesHandler_returnsFavoritesForRequestedUser()
    {
        var userId = Guid.NewGuid();
        IReadOnlyList<FavoriteCurrency> favorites = [new("R01235", "USD", "US Dollar")];
        var store = new FakeUserStore { FavoritesToReturn = favorites };
        var handler = new GetFavoritesHandler(store);

        var result = await handler.Handle(new GetFavoritesQuery(userId), CancellationToken.None);

        Assert.Equal(userId, store.FavoritesUserId);
        Assert.Equal(favorites, result);
    }

    [Fact]
    public async Task LogoutUserHandler_revokesTheProvidedTokenUntilItsExpiration()
    {
        var store = new FakeUserStore();
        var handler = new LogoutUserHandler(store);
        var expiresAt = DateTimeOffset.UtcNow.AddMinutes(10);

        await handler.Handle(new LogoutUserCommand("token-id", expiresAt), CancellationToken.None);

        Assert.Equal("token-id", store.RevokedTokenId);
        Assert.Equal(expiresAt, store.RevokedTokenExpiresAt);
    }

    private sealed class FakeUserStore : IUserStore
    {
        private readonly Dictionary<string, UserAccount> _users = new(StringComparer.Ordinal);
        public CreateUserResult ResultToReturn { get; set; } = new(true);
        public int CreateAttempts { get; private set; }
        public FavoriteMutationResult AddFavoriteResult { get; set; } = FavoriteMutationResult.Success;
        public Guid? AddFavoriteUserId { get; private set; }
        public string? AddFavoriteCurrencyId { get; private set; }
        public FavoriteMutationResult RemoveFavoriteResult { get; set; } = FavoriteMutationResult.Success;
        public Guid? RemoveFavoriteUserId { get; private set; }
        public string? RemoveFavoriteCurrencyId { get; private set; }
        public IReadOnlyList<FavoriteCurrency> FavoritesToReturn { get; set; } = [];
        public Guid? FavoritesUserId { get; private set; }
        public string? RevokedTokenId { get; private set; }
        public DateTimeOffset? RevokedTokenExpiresAt { get; private set; }
        public Task<UserAccount?> FindByNameAsync(string name, CancellationToken cancellationToken) =>
            Task.FromResult(_users.GetValueOrDefault(name));
        public Task<CreateUserResult> CreateUserAsync(UserAccount user, CancellationToken cancellationToken)
        {
            CreateAttempts++;
            if (!ResultToReturn.IsSuccess)
                return Task.FromResult(ResultToReturn);

            if (!_users.TryAdd(user.Name, user))
                return Task.FromResult(new CreateUserResult(false, "A user with this name already exists.", CreateUserFailure.UserAlreadyExists));
            return Task.FromResult(ResultToReturn);
        }
        public Task<FavoriteMutationResult> AddFavoriteAsync(Guid userId, string currencyId, CancellationToken cancellationToken)
        {
            AddFavoriteUserId = userId;
            AddFavoriteCurrencyId = currencyId;
            return Task.FromResult(AddFavoriteResult);
        }
        public Task<FavoriteMutationResult> RemoveFavoriteAsync(Guid userId, string currencyId, CancellationToken cancellationToken)
        {
            RemoveFavoriteUserId = userId;
            RemoveFavoriteCurrencyId = currencyId;
            return Task.FromResult(RemoveFavoriteResult);
        }
        public Task<IReadOnlyList<FavoriteCurrency>> GetFavoritesAsync(Guid userId, CancellationToken cancellationToken)
        {
            FavoritesUserId = userId;
            return Task.FromResult(FavoritesToReturn);
        }
        public Task RevokeTokenAsync(string tokenId, DateTimeOffset expiresAt, CancellationToken cancellationToken)
        {
            RevokedTokenId = tokenId;
            RevokedTokenExpiresAt = expiresAt;
            return Task.CompletedTask;
        }
        public Task<bool> IsTokenRevokedAsync(string tokenId, CancellationToken cancellationToken) => Task.FromResult(false);
    }

    private sealed class FakePasswordHasher : IPasswordHasher
    {
        public string Hash(string password) => $"hashed:{password}";
        public bool Verify(string password, string passwordHash) => Hash(password) == passwordHash;
    }

    private sealed class FakeTokenIssuer : ITokenIssuer
    {
        public IssuedToken Issue(Guid userId, string userName) =>
            new("test-token", "test-id", DateTimeOffset.UtcNow.AddHours(1));
    }
}
