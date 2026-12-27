namespace CurrencyHub.Persistence;

public sealed class UserFavorite
{
    public Guid UserId { get; set; }
    public string CurrencyId { get; set; } = string.Empty;
}
