using UserService.Domain;

namespace UserService.Application;

public sealed record RegisterUserCommand(string Name, string Password);
public sealed record LoginUserCommand(string Name, string Password);
public sealed record LogoutUserCommand(string TokenId, DateTimeOffset ExpiresAt);

public sealed class RegisterUserHandler(IUserStore store, IPasswordHasher passwordHasher)
{
    public async Task<OperationResult> Handle(RegisterUserCommand command, CancellationToken cancellationToken)
    {
        var name = command.Name.Trim();
        if (name.Length is < 2 or > 100 || string.IsNullOrWhiteSpace(command.Password) || command.Password.Length < 8)
            return new(false, "Name must be 2-100 characters and password must contain at least 8 characters.");

        if (await store.FindByNameAsync(name, cancellationToken) is not null)
            return new(false, "A user with this name already exists.");

        var user = new UserAccount(Guid.NewGuid(), name, passwordHasher.Hash(command.Password), DateTimeOffset.UtcNow);
        return await store.CreateUserAsync(user, cancellationToken)
            ? new(true)
            : new(false, "A user with this name already exists.");
    }
}

public sealed class LoginUserHandler(IUserStore store, IPasswordHasher passwordHasher, ITokenIssuer tokenIssuer)
{
    public async Task<IssuedToken?> Handle(LoginUserCommand command, CancellationToken cancellationToken)
    {
        var user = await store.FindByNameAsync(command.Name.Trim(), cancellationToken);
        return user is not null && passwordHasher.Verify(command.Password, user.PasswordHash)
            ? tokenIssuer.Issue(user.Id, user.Name)
            : null;
    }
}

public sealed class LogoutUserHandler(IUserStore store)
{
    public Task Handle(LogoutUserCommand command, CancellationToken cancellationToken) =>
        store.RevokeTokenAsync(command.TokenId, command.ExpiresAt, cancellationToken);
}
