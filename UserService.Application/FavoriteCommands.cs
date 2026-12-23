namespace UserService.Application;

public sealed record AddFavoriteCommand(Guid UserId, string CurrencyId);
public sealed record RemoveFavoriteCommand(Guid UserId, string CurrencyId);
public sealed record GetFavoritesQuery(Guid UserId);

public sealed class AddFavoriteHandler(IUserStore store)
{
    public Task<FavoriteMutationResult> Handle(AddFavoriteCommand command, CancellationToken cancellationToken) =>
        store.AddFavoriteAsync(command.UserId, command.CurrencyId, cancellationToken);
}

public sealed class RemoveFavoriteHandler(IUserStore store)
{
    public Task<FavoriteMutationResult> Handle(RemoveFavoriteCommand command, CancellationToken cancellationToken) =>
        store.RemoveFavoriteAsync(command.UserId, command.CurrencyId, cancellationToken);
}

public sealed class GetFavoritesHandler(IUserStore store)
{
    public Task<IReadOnlyList<FavoriteCurrency>> Handle(GetFavoritesQuery query, CancellationToken cancellationToken) =>
        store.GetFavoritesAsync(query.UserId, cancellationToken);
}
