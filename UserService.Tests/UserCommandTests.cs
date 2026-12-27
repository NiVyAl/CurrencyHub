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

    private sealed class FakeUserStore : IUserStore
    {
        private readonly Dictionary<string, UserAccount> _users = new(StringComparer.Ordinal);
        public CreateUserResult ResultToReturn { get; set; } = new(true);
        public Task<UserAccount?> FindByNameAsync(string name, CancellationToken cancellationToken) =>
            Task.FromResult(_users.GetValueOrDefault(name));
        public Task<CreateUserResult> CreateUserAsync(UserAccount user, CancellationToken cancellationToken)
        {
            if (!ResultToReturn.IsSuccess)
                return Task.FromResult(ResultToReturn);

            if (!_users.TryAdd(user.Name, user))
                return Task.FromResult(new CreateUserResult(false, "A user with this name already exists.", CreateUserFailure.UserAlreadyExists));
            return Task.FromResult(ResultToReturn);
        }
        public Task<FavoriteMutationResult> AddFavoriteAsync(Guid userId, string currencyId, CancellationToken cancellationToken) =>
            Task.FromResult(FavoriteMutationResult.Success);
        public Task<FavoriteMutationResult> RemoveFavoriteAsync(Guid userId, string currencyId, CancellationToken cancellationToken) =>
            Task.FromResult(FavoriteMutationResult.Success);
        public Task<IReadOnlyList<FavoriteCurrency>> GetFavoritesAsync(Guid userId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<FavoriteCurrency>>([]);
        public Task RevokeTokenAsync(string tokenId, DateTimeOffset expiresAt, CancellationToken cancellationToken) => Task.CompletedTask;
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
